using TaskbarGhost.Models;

namespace TaskbarGhost.Core;

public sealed class RuleEngine
{
    private readonly object _syncRoot = new();
    private readonly List<WindowRule> _rules = new();
    private readonly HashSet<nint> _userOverriddenHandles = new();
    private bool _autoRulesEnabled = true;

    public RuleEngine(IEnumerable<WindowRule>? initialRules = null, bool autoRulesEnabled = true)
    {
        _autoRulesEnabled = autoRulesEnabled;
        if (initialRules is not null)
        {
            foreach (var rule in initialRules)
            {
                _rules.Add(NormalizeRule(rule));
            }
        }
    }

    public bool AutoRulesEnabled
    {
        get
        {
            lock (_syncRoot)
            {
                return _autoRulesEnabled;
            }
        }
        set
        {
            lock (_syncRoot)
            {
                _autoRulesEnabled = value;
            }
        }
    }

    public int RuleCount
    {
        get
        {
            lock (_syncRoot)
            {
                return _rules.Count;
            }
        }
    }

    public int EnabledRuleCount
    {
        get
        {
            lock (_syncRoot)
            {
                return _rules.Count(static r => r.Enabled);
            }
        }
    }

    public IReadOnlyList<WindowRule> GetRules()
    {
        lock (_syncRoot)
        {
            return _rules.ToList();
        }
    }

    public WindowRule AddRule(WindowRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        var normalized = NormalizeRule(rule);

        lock (_syncRoot)
        {
            _rules.Add(normalized);
            return normalized;
        }
    }

    public bool UpdateRule(WindowRule updatedRule)
    {
        ArgumentNullException.ThrowIfNull(updatedRule);
        var normalized = NormalizeRule(updatedRule);

        lock (_syncRoot)
        {
            var index = _rules.FindIndex(r => string.Equals(r.Id, normalized.Id, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                return false;
            }

            _rules[index] = normalized;
            return true;
        }
    }

    public bool DeleteRule(string ruleId)
    {
        if (string.IsNullOrWhiteSpace(ruleId))
        {
            return false;
        }

        lock (_syncRoot)
        {
            var index = _rules.FindIndex(r => string.Equals(r.Id, ruleId, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                return false;
            }

            _rules.RemoveAt(index);
            return true;
        }
    }

    public bool SetRuleEnabled(string ruleId, bool enabled)
    {
        lock (_syncRoot)
        {
            var index = _rules.FindIndex(r => string.Equals(r.Id, ruleId, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                return false;
            }

            _rules[index] = _rules[index] with { Enabled = enabled };
            return true;
        }
    }

    public bool SetRuleAutoApply(string ruleId, bool autoApply)
    {
        lock (_syncRoot)
        {
            var index = _rules.FindIndex(r => string.Equals(r.Id, ruleId, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                return false;
            }

            _rules[index] = _rules[index] with { AutoApply = autoApply };
            return true;
        }
    }

    public void ReplaceRules(IEnumerable<WindowRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        lock (_syncRoot)
        {
            _rules.Clear();
            foreach (var rule in rules)
            {
                _rules.Add(NormalizeRule(rule));
            }
        }
    }

    public WindowRule? FindRuleByWindow(WindowInfo window)
    {
        ArgumentNullException.ThrowIfNull(window);

        lock (_syncRoot)
        {
            var normalizedWindowPath = NormalizePath(window.ExecutablePath);
            if (!string.IsNullOrEmpty(normalizedWindowPath))
            {
                foreach (var rule in _rules)
                {
                    if (!string.IsNullOrEmpty(rule.ExecutablePath) &&
                        string.Equals(rule.ExecutablePath, normalizedWindowPath, StringComparison.OrdinalIgnoreCase))
                    {
                        return rule;
                    }
                }
            }

            var normalizedProcess = NormalizeProcessName(window.ProcessName);
            foreach (var rule in _rules)
            {
                if (string.IsNullOrEmpty(rule.ExecutablePath) &&
                    string.Equals(NormalizeProcessName(rule.ProcessName), normalizedProcess, StringComparison.OrdinalIgnoreCase))
                {
                    return rule;
                }
            }

            return null;
        }
    }

    public WindowRule? MatchAutoApplyRule(WindowInfo window)
    {
        ArgumentNullException.ThrowIfNull(window);

        lock (_syncRoot)
        {
            if (!_autoRulesEnabled || _userOverriddenHandles.Contains(window.Handle))
            {
                return null;
            }

            var normalizedWindowPath = NormalizePath(window.ExecutablePath);
            if (string.IsNullOrEmpty(normalizedWindowPath))
            {
                return null;
            }

            foreach (var rule in _rules)
            {
                if (!rule.Enabled || !rule.AutoApply || string.IsNullOrEmpty(rule.ExecutablePath))
                {
                    continue;
                }

                if (string.Equals(rule.ExecutablePath, normalizedWindowPath, StringComparison.OrdinalIgnoreCase))
                {
                    return rule;
                }
            }

            return null;
        }
    }

    public static bool DoesRuleMatchWindow(WindowRule rule, WindowInfo window, bool forAutoApply)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(window);

        var rulePath = NormalizePath(rule.ExecutablePath);
        var windowPath = NormalizePath(window.ExecutablePath);

        if (forAutoApply)
        {
            return rule.Enabled &&
                   rule.AutoApply &&
                   !string.IsNullOrEmpty(rulePath) &&
                   !string.IsNullOrEmpty(windowPath) &&
                   string.Equals(rulePath, windowPath, StringComparison.OrdinalIgnoreCase);
        }

        if (!string.IsNullOrEmpty(rulePath))
        {
            return !string.IsNullOrEmpty(windowPath) &&
                   string.Equals(rulePath, windowPath, StringComparison.OrdinalIgnoreCase);
        }

        var ruleProc = NormalizeProcessName(rule.ProcessName);
        var windowProc = NormalizeProcessName(window.ProcessName);
        return !string.IsNullOrEmpty(ruleProc) &&
               string.Equals(ruleProc, windowProc, StringComparison.OrdinalIgnoreCase);
    }

    public void MarkUserOverride(nint windowHandle)
    {
        if (windowHandle == nint.Zero)
        {
            return;
        }

        lock (_syncRoot)
        {
            _userOverriddenHandles.Add(windowHandle);
        }
    }

    public void ClearUserOverride(nint windowHandle)
    {
        lock (_syncRoot)
        {
            _userOverriddenHandles.Remove(windowHandle);
        }
    }

    public void ClearAllUserOverrides()
    {
        lock (_syncRoot)
        {
            _userOverriddenHandles.Clear();
        }
    }

    public bool IsUserOverridden(nint windowHandle)
    {
        lock (_syncRoot)
        {
            return _userOverriddenHandles.Contains(windowHandle);
        }
    }

    public void PruneUserOverrides(IEnumerable<nint> activeHandles)
    {
        ArgumentNullException.ThrowIfNull(activeHandles);
        var activeSet = activeHandles as HashSet<nint> ?? new HashSet<nint>(activeHandles);

        lock (_syncRoot)
        {
            _userOverriddenHandles.IntersectWith(activeSet);
        }
    }

    public static string NormalizePath(string? executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            return string.Empty;
        }

        var trimmed = executablePath.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return string.Empty;
        }

        try
        {
            return Path.IsPathRooted(trimmed) ? Path.GetFullPath(trimmed) : trimmed;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return trimmed;
        }
    }

    public static string NormalizeProcessName(string? processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            return string.Empty;
        }

        var trimmed = processName.Trim();
        return trimmed.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? trimmed[..^4]
            : trimmed;
    }

    private static WindowRule NormalizeRule(WindowRule rule)
    {
        var normalizedPath = NormalizePath(rule.ExecutablePath);
        var normalizedProcess = NormalizeProcessName(rule.ProcessName);
        if (string.IsNullOrEmpty(normalizedProcess) && !string.IsNullOrEmpty(normalizedPath))
        {
            normalizedProcess = Path.GetFileNameWithoutExtension(normalizedPath);
        }

        return rule with
        {
            Id = string.IsNullOrWhiteSpace(rule.Id) ? Guid.NewGuid().ToString("N") : rule.Id,
            ProcessName = normalizedProcess,
            ExecutablePath = normalizedPath
        };
    }
}
