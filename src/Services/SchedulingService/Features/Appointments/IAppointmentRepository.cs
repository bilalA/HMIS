using Core.Contracts.Scheduling;

namespace SchedulingService.Features.Appointments;

public interface IAppointmentRepository
{
    Task<IReadOnlyList<AvailabilitySlot>> GetAvailabilityAsync(Guid providerId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);
    Task<Guid> CreateAsync(CreateAppointmentRequest request, Guid createdBy, CancellationToken cancellationToken);
    Task<IReadOnlyList<AppointmentSummary>> GetUpcomingAsync(Guid departmentId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);
}
