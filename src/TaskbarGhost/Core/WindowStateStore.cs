using TaskbarGhost.Models;

namespace TaskbarGhost.Core;

public sealed class WindowStateStore
{
    private readonly object _syncRoot = new();
    private readonly Dictionary<nint, WindowState> _states = new();

    public event Action<IReadOnlyList<WindowState>>? StateChanged;

    public int Count
    {
        get
        {
            lock (_syncRoot)
            {
                return _states.Count;
            }
        }
    }

    public int TaskbarHiddenCount
    {
        get
        {
            lock (_syncRoot)
            {
                var count = 0;
                foreach (var state in _states.Values)
                {
                    if (state.IsTaskbarButtonHidden)
                    {
                        count++;
                    }
                }

                return count;
            }
        }
    }

    public int HiddenWindowCount
    {
        get
        {
            lock (_syncRoot)
            {
                var count = 0;
                foreach (var state in _states.Values)
                {
                    if (state.IsWindowHidden)
                    {
                        count++;
                    }
                }

                return count;
            }
        }
    }

    public bool TryGet(nint handle, out WindowState state)
    {
        lock (_syncRoot)
        {
            return _states.TryGetValue(handle, out state!);
        }
    }

    public void Upsert(WindowState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        List<WindowState> snapshot;
        lock (_syncRoot)
        {
            _states[state.Handle] = state;
            snapshot = _states.Values.ToList();
        }

        StateChanged?.Invoke(snapshot);
    }

    public bool Remove(nint handle)
    {
        List<WindowState>? snapshot = null;
        bool removed;
        lock (_syncRoot)
        {
            removed = _states.Remove(handle);
            if (removed)
            {
                snapshot = _states.Values.ToList();
            }
        }

        if (removed && snapshot is not null)
        {
            StateChanged?.Invoke(snapshot);
        }

        return removed;
    }

    public IReadOnlyList<WindowState> GetAll()
    {
        lock (_syncRoot)
        {
            return _states.Values.ToList();
        }
    }

    public IReadOnlyList<WindowState> GetTaskbarHiddenWindows()
    {
        lock (_syncRoot)
        {
            return _states.Values.Where(static state => state.IsTaskbarButtonHidden).ToList();
        }
    }

    public IReadOnlyList<WindowState> GetHiddenWindows()
    {
        lock (_syncRoot)
        {
            return _states.Values
                .Where(static state => state.IsWindowHidden)
                .OrderBy(static state => state.ProcessName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(static state => state.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(static state => state.Handle)
                .ToList();
        }
    }

    public void Clear()
    {
        bool hadItems;
        lock (_syncRoot)
        {
            hadItems = _states.Count > 0;
            _states.Clear();
        }

        if (hadItems)
        {
            StateChanged?.Invoke(Array.Empty<WindowState>());
        }
    }
}
