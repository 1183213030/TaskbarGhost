namespace TaskbarGhost.Models;

public sealed record BrowserWindowDetails(
    string AppUserModelId,
    string ProfileName,
    string ActiveUrl,
    IReadOnlyList<string> Tabs)
{
    public static BrowserWindowDetails Empty { get; } = new(
        string.Empty,
        string.Empty,
        string.Empty,
        Array.Empty<string>());

    public bool HasDetails =>
        !string.IsNullOrWhiteSpace(ProfileName) ||
        !string.IsNullOrWhiteSpace(AppUserModelId) ||
        !string.IsNullOrWhiteSpace(ActiveUrl) ||
        Tabs.Count > 0;

    public string FormatSummary()
    {
        var parts = new List<string>(3);

        if (!string.IsNullOrWhiteSpace(ProfileName))
        {
            parts.Add($"[{ProfileName}]");
        }

        if (Tabs.Count > 0)
        {
            var previewTabs = Tabs.Take(3).Select(static t => t.Length <= 22 ? t : $"{t[..19]}...");
            var tabPreview = string.Join(" | ", previewTabs);
            var more = Tabs.Count > 3 ? $" +{Tabs.Count - 3}" : string.Empty;
            parts.Add($"{Tabs.Count}个标签页: {tabPreview}{more}");
        }

        if (!string.IsNullOrWhiteSpace(ActiveUrl))
        {
            var shortUrl = ActiveUrl.Length <= 42 ? ActiveUrl : $"{ActiveUrl[..39]}...";
            parts.Add(shortUrl);
        }

        return string.Join(" · ", parts);
    }
}
