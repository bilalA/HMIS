namespace Core.Contracts.Scheduling;

public sealed record AvailabilitySlot
{
    public Guid ProviderScheduleId { get; init; }
    public Guid DepartmentId { get; init; }
    public DateTime StartTime { get; init; }
    public DateTime EndTime { get; init; }
    public bool IsBooked { get; init; }
}
