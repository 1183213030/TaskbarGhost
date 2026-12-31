namespace TaskbarGhost.Models;

public enum WindowOperationStatus
{
    Succeeded = 0,
    AlreadyInTargetState = 1,
    WindowNotFound = 2,
    ProcessMismatch = 3,
    ComInitializationFailed = 4,
    ApiFailed = 5,
    AccessDenied = 6
}

public sealed record WindowOperationResult(
    nint Handle,
    WindowOperationStatus Status,
    int HResult,
    string Message)
{
    public bool IsSuccess => Status is WindowOperationStatus.Succeeded or WindowOperationStatus.AlreadyInTargetState;

    public bool ChangedState => Status == WindowOperationStatus.Succeeded;
}
