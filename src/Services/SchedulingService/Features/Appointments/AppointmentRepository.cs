using Core.Contracts.Scheduling;
using Core.Infrastructure.Data;
using Dapper;

namespace SchedulingService.Features.Appointments;

public sealed class AppointmentRepository(ISqlConnectionFactory connectionFactory) : IAppointmentRepository
{
    private readonly ISqlConnectionFactory _connectionFactory = connectionFactory;

    public async Task<IReadOnlyList<AvailabilitySlot>> GetAvailabilityAsync(Guid providerId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
    {
        const string schedulesSql = """
            SELECT ProviderScheduleId,
                   ProviderId,
                   DepartmentId,
                   DayOfWeek,
                   StartTime,
                   EndTime,
                   SlotDurationMinutes,
                   EffectiveFrom,
                   EffectiveTo
            FROM Scheduling.ProviderSchedules
            WHERE ProviderId = @ProviderId
        """;

        const string appointmentsSql = """
            SELECT AppointmentId,
                   OrganizationId,
                   FacilityId,
                   DepartmentId,
                   PatientId,
                   ProviderId,
                   RoomId,
                   StartTime,
                   EndTime,
                   StatusCode,
                   Reason,
                   Notes
            FROM Scheduling.Appointments
            WHERE ProviderId = @ProviderId
              AND StartTime < @EndUtc
              AND EndTime > @StartUtc
        """;

        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var schedules = await connection.QueryAsync<ProviderScheduleRecord>(schedulesSql, new { ProviderId = providerId });
        var appointments = await connection.QueryAsync<AppointmentRecord>(appointmentsSql, new { ProviderId = providerId, StartUtc = fromUtc, EndUtc = toUtc });

        var blocked = appointments.ToList();
        var availability = new List<AvailabilitySlot>();

        for (var date = fromUtc.Date; date <= toUtc.Date; date = date.AddDays(1))
        {
            foreach (var schedule in schedules.Where(s => s.DayOfWeek == (int)date.DayOfWeek))
            {
                var effectiveFrom = schedule.EffectiveFrom.Date;
                var effectiveTo = schedule.EffectiveTo?.Date ?? DateTime.MaxValue.Date;
                if (date < effectiveFrom || date > effectiveTo)
                {
                    continue;
                }

                var start = date.Add(schedule.StartTime);
                var end = date.Add(schedule.EndTime);

                for (var slotStart = start; slotStart < end; slotStart = slotStart.AddMinutes(schedule.SlotDurationMinutes))
                {
                    var slotEnd = slotStart.AddMinutes(schedule.SlotDurationMinutes);
                    if (slotEnd > end)
                    {
                        break;
                    }

                    var isBooked = blocked.Any(a => a.StartTime < slotEnd && a.EndTime > slotStart);
                    availability.Add(new AvailabilitySlot
                    {
                        ProviderScheduleId = schedule.ProviderScheduleId,
                        DepartmentId = schedule.DepartmentId,
                        StartTime = slotStart,
                        EndTime = slotEnd,
                        IsBooked = isBooked
                    });
                }
            }
        }

        return availability
            .Where(slot => slot.StartTime >= fromUtc && slot.EndTime <= toUtc)
            .OrderBy(slot => slot.StartTime)
            .Take(200)
            .ToList();
    }

    public async Task<Guid> CreateAsync(CreateAppointmentRequest request, Guid createdBy, CancellationToken cancellationToken)
    {
        const string conflictSql = """
            SELECT COUNT(1)
            FROM Scheduling.Appointments
            WHERE ProviderId = @ProviderId
              AND StartTime < @EndTime
              AND EndTime > @StartTime
              AND StatusCode NOT IN ('CANCELLED', 'NO_SHOW')
        """;

        const string insertSql = """
            INSERT INTO Scheduling.Appointments (
                OrganizationId,
                FacilityId,
                DepartmentId,
                PatientId,
                ProviderId,
                RoomId,
                StartTime,
                EndTime,
                StatusCode,
                Reason,
                Notes,
                CreatedBy)
            OUTPUT INSERTED.AppointmentId
            VALUES (
                @OrganizationId,
                @FacilityId,
                @DepartmentId,
                @PatientId,
                @ProviderId,
                @RoomId,
                @StartTime,
                @EndTime,
                'SCHEDULED',
                @Reason,
                @Notes,
                @CreatedBy)
        """;

        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var conflictCount = await connection.ExecuteScalarAsync<int>(conflictSql, request);
        if (conflictCount > 0)
        {
            throw new InvalidOperationException("Provider already has an overlapping appointment.");
        }

        var parameters = new
        {
            request.OrganizationId,
            request.FacilityId,
            request.DepartmentId,
            request.PatientId,
            request.ProviderId,
            request.RoomId,
            request.StartTime,
            request.EndTime,
            request.Reason,
            request.Notes,
            CreatedBy = createdBy
        };

        return await connection.ExecuteScalarAsync<Guid>(insertSql, parameters);
    }

    public async Task<IReadOnlyList<AppointmentSummary>> GetUpcomingAsync(Guid departmentId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT TOP 50
                   AppointmentId,
                   StartTime,
                   EndTime,
                   StatusCode AS Status,
                   p.FirstName + ' ' + p.LastName AS PatientName,
                   u.DisplayName AS ProviderName
            FROM Scheduling.Appointments a
            JOIN Core.Patients p ON p.PatientId = a.PatientId
            JOIN Core.Users u ON u.UserId = a.ProviderId
            WHERE a.DepartmentId = @DepartmentId
              AND a.StartTime BETWEEN @StartUtc AND @EndUtc
            ORDER BY a.StartTime ASC
        """;

        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var results = await connection.QueryAsync<AppointmentSummary>(sql, new { DepartmentId = departmentId, StartUtc = fromUtc, EndUtc = toUtc });
        return results.ToList();
    }
}
