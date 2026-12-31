using System.Runtime.InteropServices;

namespace TaskbarGhost.Native;

public enum HotKeyAction
{
    HideActiveWindow = 1001,
    OpenRestoreList = 1002,
    RestoreAll = 1003,
    ToggleMainWindow = 1004
}

public sealed record HotKeyRegistrationResult(
    HotKeyAction Action,
    string ShortcutText,
    bool Succeeded,
    int Win32Error,
    string Message);

public interface IHotKeyRegistrar
{
    bool RegisterHotKey(nint windowHandle, int id, uint modifiers, uint virtualKey, out int lastError);
    bool UnregisterHotKey(nint windowHandle, int id);
}

internal sealed class Win32HotKeyRegistrar : IHotKeyRegistrar
{
    public bool RegisterHotKey(nint windowHandle, int id, uint modifiers, uint virtualKey, out int lastError)
    {
        var ok = NativeMethods.RegisterHotKey(windowHandle, id, modifiers, virtualKey);
        lastError = ok ? 0 : Marshal.GetLastWin32Error();
        return ok;
    }

    public bool UnregisterHotKey(nint windowHandle, int id) =>
        NativeMethods.UnregisterHotKey(windowHandle, id);
}

public sealed class HotKeyManager : IDisposable
{
    private readonly IHotKeyRegistrar _registrar;
    private readonly Dictionary<int, HotKeyAction> _registeredIds = new();
    private nint _boundWindowHandle;
    private bool _disposed;

    public HotKeyManager()
        : this(new Win32HotKeyRegistrar())
    {
    }

    internal HotKeyManager(IHotKeyRegistrar registrar)
    {
        _registrar = registrar ?? throw new ArgumentNullException(nameof(registrar));
    }

    public static uint RegisterTaskbarCreatedMessage() =>
        NativeMethods.RegisterWindowMessage("TaskbarCreated");

    public static bool IsHotKeyMessage(int msg) => msg == NativeConstants.WmHotKey;

    public static bool TryParseShortcut(
        string? shortcutText,
        out uint modifiers,
        out uint virtualKey,
        out string normalizedText,
        out string error)
    {
        modifiers = 0;
        virtualKey = 0;
        normalizedText = string.Empty;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(shortcutText))
        {
            error = "快捷键不能为空。";
            return false;
        }

        var parts = shortcutText.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2)
        {
            error = "全局快捷键必须包含修饰键（如 Ctrl+Alt+H）。";
            return false;
        }

        var hasCtrl = false;
        var hasAlt = false;
        var hasShift = false;
        var hasWin = false;
        string? keyToken = null;

        foreach (var rawPart in parts)
        {
            var part = rawPart.Trim();
            if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) || part.Equals("Control", StringComparison.OrdinalIgnoreCase))
            {
                hasCtrl = true;
                modifiers |= NativeConstants.ModControl;
            }
            else if (part.Equals("Alt", StringComparison.OrdinalIgnoreCase))
            {
                hasAlt = true;
                modifiers |= NativeConstants.ModAlt;
            }
            else if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase))
            {
                hasShift = true;
                modifiers |= NativeConstants.ModShift;
            }
            else if (part.Equals("Win", StringComparison.OrdinalIgnoreCase))
            {
                hasWin = true;
                modifiers |= NativeConstants.ModWin;
            }
            else if (keyToken is null)
            {
                keyToken = part;
            }
            else
            {
                error = $"快捷键“{shortcutText}”包含多个主键。";
                return false;
            }
        }

        if (modifiers == 0 || string.IsNullOrEmpty(keyToken))
        {
            error = $"无法解析快捷键“{shortcutText}”，示例格式：Ctrl+Alt+H。";
            return false;
        }

        if (!TryParseKeyToken(keyToken, out virtualKey, out var normalizedKey))
        {
            error = $"不支持的主键“{keyToken}”，请使用 A-Z、0-9 或 F1-F12。";
            return false;
        }

        var tokens = new List<string>();
        if (hasCtrl) tokens.Add("Ctrl");
        if (hasAlt) tokens.Add("Alt");
        if (hasShift) tokens.Add("Shift");
        if (hasWin) tokens.Add("Win");
        tokens.Add(normalizedKey);

        normalizedText = string.Join("+", tokens);
        return true;
    }

    public IReadOnlyList<HotKeyRegistrationResult> RegisterAll(
        nint windowHandle,
        IReadOnlyDictionary<HotKeyAction, string> bindings)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(bindings);

        UnregisterAll();
        _boundWindowHandle = windowHandle;

        var results = new List<HotKeyRegistrationResult>(bindings.Count);
        var seenCombos = new HashSet<(uint Modifiers, uint Key)>();

        foreach (var (action, shortcutText) in bindings)
        {
            if (string.IsNullOrWhiteSpace(shortcutText))
            {
                results.Add(new HotKeyRegistrationResult(action, string.Empty, true, 0, "未启用此快捷键。"));
                continue;
            }

            if (!TryParseShortcut(shortcutText, out var modifiers, out var virtualKey, out var normalized, out var parseError))
            {
                results.Add(new HotKeyRegistrationResult(action, shortcutText, false, 0, parseError));
                continue;
            }

            if (!seenCombos.Add((modifiers, virtualKey)))
            {
                results.Add(new HotKeyRegistrationResult(action, normalized, false, NativeConstants.ErrorHotKeyAlreadyRegistered, $"快捷键“{normalized}”与其他功能重复，已跳过注册。"));
                continue;
            }

            if (windowHandle == nint.Zero)
            {
                results.Add(new HotKeyRegistrationResult(action, normalized, false, 0, "窗口句柄尚未创建，无法注册全局快捷键。"));
                continue;
            }

            var id = (int)action;
            if (_registrar.RegisterHotKey(windowHandle, id, modifiers | NativeConstants.ModNoRepeat, virtualKey, out var lastError))
            {
                _registeredIds[id] = action;
                results.Add(new HotKeyRegistrationResult(action, normalized, true, 0, $"已注册快捷键 {normalized}"));
            }
            else
            {
                var conflictMessage = lastError == NativeConstants.ErrorHotKeyAlreadyRegistered
                    ? $"快捷键“{normalized}”已被其他程序占用（冲突），请在设置中更换快捷键。"
                    : $"快捷键“{normalized}”注册失败（Win32Error={lastError}）。";
                results.Add(new HotKeyRegistrationResult(action, normalized, false, lastError, conflictMessage));
            }
        }

        return results;
    }

    public bool TryResolveAction(int hotKeyId, out HotKeyAction action) =>
        _registeredIds.TryGetValue(hotKeyId, out action);

    public void UnregisterAll()
    {
        if (_boundWindowHandle != nint.Zero)
        {
            foreach (var id in _registeredIds.Keys)
            {
                _registrar.UnregisterHotKey(_boundWindowHandle, id);
            }
        }

        _registeredIds.Clear();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        UnregisterAll();
    }

    private static bool TryParseKeyToken(string token, out uint virtualKey, out string normalized)
    {
        virtualKey = 0;
        normalized = string.Empty;

        if (token.Length == 1)
        {
            var ch = char.ToUpperInvariant(token[0]);
            if (ch is >= 'A' and <= 'Z' or >= '0' and <= '9')
            {
                virtualKey = ch;
                normalized = ch.ToString();
                return true;
            }
        }

        if (token.StartsWith("F", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(token[1..], out var fNum) &&
            fNum is >= 1 and <= 12)
        {
            virtualKey = (uint)(0x70 + (fNum - 1));
            normalized = $"F{fNum}";
            return true;
        }

        return false;
    }
}
