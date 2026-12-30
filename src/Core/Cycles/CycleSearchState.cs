namespace PolarisDelta.Core.Cycles;

/// <summary>Estado de una <see cref="CycleSearchJob"/>.</summary>
public enum CycleSearchState
{
    Idle,
    Running,
    Completed,
    Failed,
    Cancelled,
}
