using System.Text.Json.Serialization;

namespace TaskbarGhost.Models;

public sealed record WindowRule
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string ProcessName { get; init; } = string.Empty;
    public string ExecutablePath { get; init; } = string.Empty;
    public string ProfileFilter { get; init; } = string.Empty;
    public string TitleOrTabKeyword { get; init; } = string.Empty;

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public WindowDisplayMode Mode { get; init; } = WindowDisplayMode.TaskbarOnly;

    public bool Enabled { get; init; } = true;
    public bool AutoApply { get; init; } = true;

    [JsonIgnore]
    public string ModeDisplayText => Mode switch
    {
        WindowDisplayMode.TaskbarOnly => "仅隐藏任务栏",
        WindowDisplayMode.HideWindow => "隐藏窗口",
        _ => "正常显示"
    };

    [JsonIgnore]
    public string StatusDisplayText => Enabled ? "已启用" : "已禁用";

    [JsonIgnore]
    public string AutoApplyDisplayText => AutoApply ? "自动应用" : "仅手动应用";

    [JsonIgnore]
    public string ScopeFilterDisplayText
    {
        get
        {
            var parts = new List<string>(2);
            if (!string.IsNullOrWhiteSpace(ProfileFilter))
            {
                parts.Add($"配置:{ProfileFilter}");
            }

            if (!string.IsNullOrWhiteSpace(TitleOrTabKeyword))
            {
                parts.Add($"标签/标题:{TitleOrTabKeyword}");
            }

            return parts.Count == 0 ? "全部窗口" : string.Join(" · ", parts);
        }
    }
}
