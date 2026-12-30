namespace ClinicScheduling.Domain;

public sealed record PageRequest(int Page = 1, int PageSize = 20);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public sealed record User(
    int Id,
    string Email,
    string Role,
    string DisplayName
);

// No entity holds a collection property.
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

public interface IClinicRepository
{
    Task<PagedResult<TimeSlot>> GetSlotsAsync(PageRequest paging, CancellationToken cancellationToken = default);
    Task<TimeSlot?> GetSlotByIdAsync(int slotId, CancellationToken cancellationToken = default);
    Task<TimeSlot> AddSlotAsync(TimeSlot slot, CancellationToken cancellationToken = default);
    Task<bool> DeleteSlotAsync(int slotId, CancellationToken cancellationToken = default);

    Task<PagedResult<Appointment>> GetAppointmentsAsync(PageRequest paging, int? patientUserIdFilter = null, CancellationToken cancellationToken = default);
    Task<Appointment?> GetAppointmentByIdAsync(int appointmentId, CancellationToken cancellationToken = default);
    Task<Appointment> AddAppointmentAsync(Appointment appointment, CancellationToken cancellationToken = default);
    Task<Appointment> UpdateAppointmentAsync(Appointment appointment, CancellationToken cancellationToken = default);

    Task<ConsultationNote?> GetNoteByAppointmentIdAsync(int appointmentId, CancellationToken cancellationToken = default);
    Task<ConsultationNote> AddNoteAsync(ConsultationNote note, CancellationToken cancellationToken = default);
}
