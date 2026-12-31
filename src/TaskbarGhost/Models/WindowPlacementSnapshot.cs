namespace TaskbarGhost.Models;

public sealed record WindowPlacementSnapshot(
    int Flags,
    int ShowCmd,
    int MinPositionX,
    int MinPositionY,
    int MaxPositionX,
    int MaxPositionY,
    int NormalLeft,
    int NormalTop,
    int NormalRight,
    int NormalBottom);
