using System.Runtime.InteropServices;
using System.Windows.Automation;
using TaskbarGhost.Models;

namespace TaskbarGhost.Native;

internal interface IBrowserTabInspector
{
    bool IsSupportedBrowser(string processName);
    BrowserWindowDetails Inspect(nint windowHandle, string processName, string title, bool forceRefresh = false);
    void PruneCache(IEnumerable<nint> activeHandles);
}

internal sealed class BrowserTabInspector : IBrowserTabInspector
{
    private const int MaxTraversalDepth = 9;
    private const int MaxVisitedNodes = 280;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(2.5);

    private static readonly HashSet<string> BrowserProcessNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "chrome",
        "msedge",
        "firefox",
        "brave",
        "vivaldi",
        "opera",
        "arc",
        "chromium",
        "360chrome",
        "360se",
        "qqbrowser",
        "sogouexplorer",
        "centbrowser",
        "waterfox",
        "librewolf"
    };

    private sealed record CacheEntry(string Title, BrowserWindowDetails Details, DateTimeOffset CapturedUtc);

    private readonly object _cacheLock = new();
    private readonly Dictionary<nint, CacheEntry> _cache = new();

    public bool IsSupportedBrowser(string processName) =>
        !string.IsNullOrWhiteSpace(processName) && BrowserProcessNames.Contains(processName.Trim());

    public BrowserWindowDetails Inspect(nint windowHandle, string processName, string title, bool forceRefresh = false)
    {
        if (windowHandle == nint.Zero || !IsSupportedBrowser(processName))
        {
            return BrowserWindowDetails.Empty;
        }

        var now = DateTimeOffset.UtcNow;
        if (!forceRefresh)
        {
            lock (_cacheLock)
            {
                if (_cache.TryGetValue(windowHandle, out var cached) &&
                    string.Equals(cached.Title, title, StringComparison.Ordinal) &&
                    now - cached.CapturedUtc <= CacheDuration)
                {
                    return cached.Details;
                }
            }
        }

        var (aumid, propProfile) = WindowPropertyStore.ReadAppIdentity(windowHandle);
        var (uiaProfile, activeUrl, tabs) = InspectViaUiAutomation(windowHandle);

        var profileName = !string.IsNullOrWhiteSpace(propProfile) ? propProfile : uiaProfile;
        var details = new BrowserWindowDetails(aumid, profileName, activeUrl, tabs);

        lock (_cacheLock)
        {
            _cache[windowHandle] = new CacheEntry(title, details, now);
        }

        return details;
    }

    public void PruneCache(IEnumerable<nint> activeHandles)
    {
        var active = activeHandles as HashSet<nint> ?? new HashSet<nint>(activeHandles);
        lock (_cacheLock)
        {
            var staleKeys = _cache.Keys.Where(k => !active.Contains(k)).ToList();
            foreach (var key in staleKeys)
            {
                _cache.Remove(key);
            }
        }
    }

    private static (string ProfileName, string ActiveUrl, IReadOnlyList<string> Tabs) InspectViaUiAutomation(nint windowHandle)
    {
        var tabs = new List<string>();
        var profileName = string.Empty;
        var activeUrl = string.Empty;

        try
        {
            var root = AutomationElement.FromHandle(windowHandle);
            if (root is null)
            {
                return (profileName, activeUrl, tabs);
            }

            var walker = TreeWalker.ControlViewWalker;
            var stack = new Stack<(AutomationElement Element, int Depth)>();
            stack.Push((root, 0));

            var visited = 0;
            while (stack.Count > 0 && visited < MaxVisitedNodes)
            {
                var (element, depth) = stack.Pop();
                visited++;

                if (depth > MaxTraversalDepth)
                {
                    continue;
                }

                ControlType controlType;
                string className;
                try
                {
                    controlType = element.Current.ControlType;
                    className = element.Current.ClassName ?? string.Empty;
                }
                catch (Exception ex) when (ex is ElementNotAvailableException or COMException or InvalidOperationException)
                {
                    continue;
                }

                // Skip web content DOM subtrees to keep inspection fast (~50-120ms) and avoid DOM noise.
                if (controlType == ControlType.Document ||
                    className.Equals("Chrome_RenderWidgetHostHWND", StringComparison.OrdinalIgnoreCase) ||
                    className.Equals("MozillaContentWindowClass", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (controlType == ControlType.TabItem)
                {
                    var tabName = TryReadName(element);
                    if (!string.IsNullOrWhiteSpace(tabName))
                    {
                        tabs.Add(CleanTabTitle(tabName));
                    }

                    continue;
                }

                if (string.IsNullOrEmpty(profileName) &&
                    (controlType == ControlType.Button || controlType == ControlType.MenuItem))
                {
                    if (className.Equals("AvatarToolbarButton", StringComparison.OrdinalIgnoreCase))
                    {
                        var btnName = TryReadName(element);
                        if (!string.IsNullOrWhiteSpace(btnName))
                        {
                            profileName = btnName.Trim();
                        }
                    }
                }

                if (string.IsNullOrEmpty(activeUrl) && controlType == ControlType.Edit)
                {
                    var editName = TryReadName(element);
                    if (className.Equals("OmniboxViewViews", StringComparison.OrdinalIgnoreCase) ||
                        editName.Contains("地址", StringComparison.OrdinalIgnoreCase) ||
                        editName.Contains("Address", StringComparison.OrdinalIgnoreCase))
                    {
                        activeUrl = TryReadValuePattern(element);
                    }
                }

                if (depth >= MaxTraversalDepth)
                {
                    continue;
                }

                // Collect children and push in reverse order so left-to-right tab order is preserved.
                var children = new List<AutomationElement>();
                try
                {
                    var child = walker.GetFirstChild(element);
                    while (child is not null && children.Count < 80)
                    {
                        children.Add(child);
                        child = walker.GetNextSibling(child);
                    }
                }
                catch (Exception ex) when (ex is ElementNotAvailableException or COMException or InvalidOperationException)
                {
                }

                for (var i = children.Count - 1; i >= 0; i--)
                {
                    stack.Push((children[i], depth + 1));
                }
            }
        }
        catch (Exception ex) when (ex is ElementNotAvailableException or COMException or InvalidOperationException or ArgumentException)
        {
        }

        return (profileName, activeUrl, tabs);
    }

    private static string TryReadName(AutomationElement element)
    {
        try
        {
            return element.Current.Name ?? string.Empty;
        }
        catch (Exception ex) when (ex is ElementNotAvailableException or COMException or InvalidOperationException)
        {
            return string.Empty;
        }
    }

    private static string TryReadValuePattern(AutomationElement element)
    {
        try
        {
            if (element.TryGetCurrentPattern(ValuePattern.Pattern, out var patternObj) &&
                patternObj is ValuePattern valuePattern)
            {
                return valuePattern.Current.Value ?? string.Empty;
            }
        }
        catch (Exception ex) when (ex is ElementNotAvailableException or COMException or InvalidOperationException)
        {
        }

        return string.Empty;
    }

    internal static string CleanTabTitle(string rawTabName)
    {
        var cleaned = rawTabName.Trim();
        // Strip Chrome/Edge accessibility suffixes like " - 内存使用量..." or trailing newlines
        var newlineIdx = cleaned.IndexOfAny(new[] { '\r', '\n' });
        if (newlineIdx > 0)
        {
            cleaned = cleaned[..newlineIdx].Trim();
        }

        return cleaned;
    }
}
