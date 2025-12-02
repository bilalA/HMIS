namespace Core.Contracts.Scheduling;

public sealed record ProviderScheduleRecord
{
    public Guid ProviderScheduleId { get; init; }
    public Guid ProviderId { get; init; }
    public Guid DepartmentId { get; init; }
    public int DayOfWeek { get; init; }
    public TimeSpan StartTime { get; init; }
    public TimeSpan EndTime { get; init; }
    public int SlotDurationMinutes { get; init; }
    public DateTime EffectiveFrom { get; init; }
    public DateTime? EffectiveTo { get; init; }
}
