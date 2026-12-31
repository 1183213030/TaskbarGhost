using System.Runtime.InteropServices;

namespace TaskbarGhost.Native;

[ComImport]
[Guid("56FDF342-FD6D-11D0-958A-006097C9A090")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ITaskbarList
{
    [PreserveSig]
    int HrInit();

    [PreserveSig]
    int AddTab(nint hwnd);

    [PreserveSig]
    int DeleteTab(nint hwnd);

    [PreserveSig]
    int ActivateTab(nint hwnd);

    [PreserveSig]
    int SetActiveAlt(nint hwnd);
}

[ComImport]
[Guid("56FDF344-FD6D-11D0-958A-006097C9A090")]
[ClassInterface(ClassInterfaceType.None)]
internal sealed class TaskbarListCoClass
{
}

public interface ITaskbarListClient : IDisposable
{
    int EnsureInitialized();
    int Reinitialize();
    int DeleteTab(nint windowHandle);
    int AddTab(nint windowHandle);
}

public sealed class TaskbarListClient : ITaskbarListClient
{
    private const int SOk = 0;
    private const int EFail = unchecked((int)0x80004005);

    private readonly object _syncRoot = new();
    private object? _comObject;
    private ITaskbarList? _taskbarList;
    private bool _initialized;
    private bool _disposed;

    public int EnsureInitialized()
    {
        lock (_syncRoot)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_initialized && _taskbarList is not null)
            {
                return SOk;
            }

            return InitializeCore();
        }
    }

    public int Reinitialize()
    {
        lock (_syncRoot)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            ReleaseComObjectCore();
            return InitializeCore();
        }
    }

    public int DeleteTab(nint windowHandle)
    {
        lock (_syncRoot)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            var initHr = EnsureInitializedCore();
            if (initHr < 0 || _taskbarList is null)
            {
                return initHr < 0 ? initHr : EFail;
            }

            try
            {
                return _taskbarList.DeleteTab(windowHandle);
            }
            catch (COMException ex)
            {
                return ex.HResult;
            }
        }
    }

    public int AddTab(nint windowHandle)
    {
        lock (_syncRoot)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            var initHr = EnsureInitializedCore();
            if (initHr < 0 || _taskbarList is null)
            {
                return initHr < 0 ? initHr : EFail;
            }

            try
            {
                return _taskbarList.AddTab(windowHandle);
            }
            catch (COMException ex)
            {
                return ex.HResult;
            }
        }
    }

    public void Dispose()
    {
        lock (_syncRoot)
        {
            if (_disposed)
            {
                return;
            }

            ReleaseComObjectCore();
            _disposed = true;
        }
    }

    private int EnsureInitializedCore()
    {
        if (_initialized && _taskbarList is not null)
        {
            return SOk;
        }

        return InitializeCore();
    }

    private int InitializeCore()
    {
        try
        {
            object comObject = new TaskbarListCoClass();
            var taskbarList = (ITaskbarList)comObject;
            var hr = taskbarList.HrInit();
            if (hr < 0)
            {
                Marshal.ReleaseComObject(comObject);
                return hr;
            }

            _comObject = comObject;
            _taskbarList = taskbarList;
            _initialized = true;
            return hr;
        }
        catch (COMException ex)
        {
            ReleaseComObjectCore();
            return ex.HResult;
        }
        catch (InvalidCastException)
        {
            ReleaseComObjectCore();
            return EFail;
        }
    }

    private void ReleaseComObjectCore()
    {
        _initialized = false;
        _taskbarList = null;

        if (_comObject is not null)
        {
            if (Marshal.IsComObject(_comObject))
            {
                Marshal.ReleaseComObject(_comObject);
            }

            _comObject = null;
        }
    }
}
