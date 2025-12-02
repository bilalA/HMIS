namespace Core.Contracts.Scheduling;

public sealed record CreateAppointmentRequest
{
    public Guid OrganizationId { get; init; }
    public Guid FacilityId { get; init; }
    public Guid DepartmentId { get; init; }
    public Guid PatientId { get; init; }
    public Guid ProviderId { get; init; }
    public Guid? RoomId { get; init; }
    public DateTime StartTime { get; init; }
    public DateTime EndTime { get; init; }
    public string? Reason { get; init; }
    public string? Notes { get; init; }
}
