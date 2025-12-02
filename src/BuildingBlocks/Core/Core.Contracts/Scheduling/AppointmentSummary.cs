namespace Core.Contracts.Scheduling;

public sealed record AppointmentSummary(Guid AppointmentId, DateTime StartTime, DateTime EndTime, string Status, string PatientName, string ProviderName);
