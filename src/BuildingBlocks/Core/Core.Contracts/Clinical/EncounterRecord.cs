namespace Core.Contracts.Clinical;

public sealed record EncounterRecord
{
    public Guid EncounterId { get; init; }
    public Guid PatientId { get; init; }
    public Guid FacilityId { get; init; }
    public Guid DepartmentId { get; init; }
    public Guid? AppointmentId { get; init; }
    public string EncounterType { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime AdmittedAt { get; init; }
    public DateTime? DischargedAt { get; init; }
}
