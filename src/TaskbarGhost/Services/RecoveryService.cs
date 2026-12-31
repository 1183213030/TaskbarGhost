using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskbarGhost.Core;
using TaskbarGhost.Models;
using TaskbarGhost.Native;

namespace TaskbarGhost.Services;

public sealed record PersistedWindowRecord(
    long Handle,
    uint ProcessId,
    string ProcessName,
    string ExecutablePath,
    string Title,
    string ClassName,
    bool IsTaskbarButtonHidden,
    bool IsWindowHidden,
    DateTimeOffset LastUpdatedUtc,
    WindowPlacementSnapshot? OriginalPlacement);

public sealed record RecoveryReport(
    int TotalFound,
    int RestoredCount,
    int StaleCleanedCount,
    int FailedCount,
    IReadOnlyList<string> Details);

public sealed class RecoveryService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly object _syncRoot = new();
    private readonly LoggingService _logger;

    public RecoveryService(string? recoveryFilePath = null, LoggingService? logger = null)
    {
        RecoveryFilePath = string.IsNullOrWhiteSpace(recoveryFilePath)
            ? GetDefaultRecoveryFilePath()
            : recoveryFilePath;
        _logger = logger ?? new LoggingService();
    }

    public string RecoveryFilePath { get; }

    public static string GetDefaultRecoveryFilePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "TaskbarGhost", "recovery-state.json");
    }

    public IReadOnlyList<PersistedWindowRecord> LoadRecords()
    {
        lock (_syncRoot)
        {
            if (!File.Exists(RecoveryFilePath))
            {
                return Array.Empty<PersistedWindowRecord>();
            }

            try
            {
                var json = File.ReadAllText(RecoveryFilePath);
                return JsonSerializer.Deserialize<List<PersistedWindowRecord>>(json, JsonOptions)
                       ?? new List<PersistedWindowRecord>();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                _logger.Error("读取异常恢复状态文件失败，已保留原文件备份。", ex);
                TryBackupCorruptFile();
                return Array.Empty<PersistedWindowRecord>();
            }
        }
    }

    public void SaveStates(IReadOnlyList<WindowState> managedStates)
    {
        ArgumentNullException.ThrowIfNull(managedStates);

        var records = managedStates
            .Where(static s => s.IsTaskbarButtonHidden || s.IsWindowHidden)
            .Select(static s => new PersistedWindowRecord(
                s.Handle.ToInt64(),
                s.ProcessId,
                s.ProcessName,
                s.ExecutablePath,
                s.Title,
                s.ClassName,
                s.IsTaskbarButtonHidden,
                s.IsWindowHidden,
                s.LastUpdatedUtc,
                s.OriginalPlacement))
            .ToList();

        SaveRecords(records);
    }

    public void SaveRecords(IReadOnlyList<PersistedWindowRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);

        lock (_syncRoot)
        {
            try
            {
                if (records.Count == 0)
                {
                    if (File.Exists(RecoveryFilePath))
                    {
                        File.Delete(RecoveryFilePath);
                    }

                    return;
                }

                var directory = Path.GetDirectoryName(RecoveryFilePath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var tempPath = $"{RecoveryFilePath}.{Guid.NewGuid():N}.tmp";
                var json = JsonSerializer.Serialize(records, JsonOptions);
                try
                {
                    File.WriteAllText(tempPath, json);
                    File.Move(tempPath, RecoveryFilePath, overwrite: true);
                }
                finally
                {
                    if (File.Exists(tempPath))
                    {
                        try
                        {
                            File.Delete(tempPath);
                        }
                        catch (IOException)
                        {
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Error("保存异常恢复状态记录失败。", ex);
            }
        }
    }

    public RecoveryReport RecoverPersistedWindows(
        IWindowInspector windowInspector,
        IWindowVisibilityClient visibilityClient,
        ITaskbarListClient taskbarClient)
    {
        ArgumentNullException.ThrowIfNull(windowInspector);
        ArgumentNullException.ThrowIfNull(visibilityClient);
        ArgumentNullException.ThrowIfNull(taskbarClient);

        var records = LoadRecords();
        if (records.Count == 0)
        {
            return new RecoveryReport(0, 0, 0, 0, Array.Empty<string>());
        }

        _logger.Info($"检测到 {records.Count} 条上次未恢复的窗口状态记录，开始执行启动恢复。");

        var remaining = new List<PersistedWindowRecord>();
        var details = new List<string>();
        var restored = 0;
        var staleCleaned = 0;
        var failed = 0;

        foreach (var record in records)
        {
            var hwnd = (nint)record.Handle;
            if (hwnd == nint.Zero || !windowInspector.IsWindow(hwnd))
            {
                staleCleaned++;
                details.Add($"已清理失效窗口记录：{record.ProcessName} (0x{record.Handle:X})");
                continue;
            }

            if (!windowInspector.TryGetProcessId(hwnd, out var livePid) || livePid != record.ProcessId)
            {
                staleCleaned++;
                details.Add($"跳过已复用句柄 0x{record.Handle:X}（原 PID {record.ProcessId}，现 PID {livePid}）。");
                continue;
            }

            var windowOk = true;
            if (record.IsWindowHidden)
            {
                if (record.OriginalPlacement is not null)
                {
                    var restoreCmd = record.OriginalPlacement.ShowCmd == NativeConstants.SwHide
                        ? NativeConstants.SwShowNormal
                        : record.OriginalPlacement.ShowCmd;
                    visibilityClient.SetWindowPlacement(hwnd, record.OriginalPlacement, restoreCmd);
                }

                if (!visibilityClient.IsWindowVisible(hwnd))
                {
                    visibilityClient.ShowWindow(hwnd, NativeConstants.SwShow, out _);
                }

                windowOk = visibilityClient.IsWindowVisible(hwnd);
            }

            var taskbarOk = true;
            if (record.IsTaskbarButtonHidden)
            {
                var initHr = taskbarClient.EnsureInitialized();
                if (initHr < 0)
                {
                    taskbarOk = false;
                }
                else
                {
                    taskbarOk = taskbarClient.AddTab(hwnd) >= 0;
                }
            }

            if (windowOk && taskbarOk)
            {
                restored++;
                details.Add($"已恢复上次遗留窗口：{record.ProcessName} - {record.Title} (0x{record.Handle:X})");
                _logger.Info($"启动恢复成功：{record.ProcessName} ({record.Title}, 0x{record.Handle:X}, PID={record.ProcessId})");
            }
            else
            {
                failed++;
                remaining.Add(record with
                {
                    IsWindowHidden = record.IsWindowHidden && !windowOk,
                    IsTaskbarButtonHidden = record.IsTaskbarButtonHidden && !taskbarOk
                });
                var msg = $"启动恢复失败：{record.ProcessName} - {record.Title} (0x{record.Handle:X})，已保留记录待重试。";
                details.Add(msg);
                _logger.Warn(msg);
            }
        }

        // Preserve any unconfirmed failed records on disk; never silently discard.
        SaveRecords(remaining);

        return new RecoveryReport(records.Count, restored, staleCleaned, failed, details);
    }

    private void TryBackupCorruptFile()
    {
        try
        {
            if (File.Exists(RecoveryFilePath))
            {
                var backupPath = $"{RecoveryFilePath}.corrupt.{DateTime.UtcNow:yyyyMMddHHmmss}";
                File.Copy(RecoveryFilePath, backupPath, overwrite: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
