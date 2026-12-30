namespace ClinicScheduling.Api.Domain;

// Pure domain entities: no framework attributes and no navigation collection properties.
public sealed record User(
    int Id,
    string Email,
    string Role,
    string DisplayName
);

public sealed record TimeSlot(
    int Id,
    int DoctorUserId,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    bool IsBooked,
    byte[] RowVersion
);

public sealed record Appointment(
    int Id,
    int PatientUserId,
    int TimeSlotId,
    string Status,
    byte[] RowVersion
);

public sealed record ConsultationNote(
    int Id,
    int AppointmentId,
    int AuthorDoctorUserId,
    string Summary,
    DateTimeOffset CreatedAtUtc
);

public interface IUserRepository
{
    Task<PagedResult<User>> GetUsersPagedAsync(int page, int pageSize, CancellationToken ct = default);
    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);
}

public interface ISlotRepository
{
    Task<PagedResult<TimeSlot>> GetOpenSlotsPagedAsync(int page, int pageSize, CancellationToken ct = default);
    Task<TimeSlot?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<TimeSlot> AddAsync(int doctorUserId, DateTimeOffset startsAtUtc, DateTimeOffset endsAtUtc, CancellationToken ct = default);
    Task<bool> TryBookSlotAsync(int slotId, CancellationToken ct = default);
}

public interface IAppointmentRepository
{
    Task<PagedResult<Appointment>> GetAppointmentsPagedAsync(int page, int pageSize, CancellationToken ct = default);
    Task<Appointment?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Appointment> AddAsync(int patientUserId, int timeSlotId, string status, CancellationToken ct = default);
    Task<Appointment> UpdateStatusAsync(int id, string status, CancellationToken ct = default);
}

public interface INoteRepository
{
    Task<ConsultationNote?> GetByAppointmentIdAsync(int appointmentId, CancellationToken ct = default);
    Task<ConsultationNote> AddAsync(int appointmentId, int doctorUserId, string summary, CancellationToken ct = default);
}
