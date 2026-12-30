using ClinicScheduling.Api.Common;

namespace ClinicScheduling.Api.Contracts;

public sealed record CreateSlotRequest(
    int DoctorUserId,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc
);

public sealed record SlotResponse(
    int Id,
    int DoctorUserId,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    bool IsBooked
);

public sealed record BookAppointmentRequest(
    int PatientUserId,
    int TimeSlotId
);

public sealed record AppointmentResponse(
    int Id,
    int PatientUserId,
    int TimeSlotId,
    string Status
);

public sealed record CompleteConsultationNoteRequest(
    int DoctorUserId,
    string Summary
);

public sealed record ConsultationNoteResponse(
    int Id,
    int AppointmentId,
    int AuthorDoctorUserId,
    string Summary,
    DateTimeOffset CreatedAtUtc
);

public interface ISlotService
{
    Task<Result<SlotResponse>> CreateSlotAsync(CreateSlotRequest request, CancellationToken ct = default);
    Task<Result<PagedResult<SlotResponse>>> ListOpenSlotsAsync(int page, int pageSize, CancellationToken ct = default);
}

public interface IAppointmentService
{
    Task<Result<AppointmentResponse>> BookAppointmentAsync(BookAppointmentRequest request, CancellationToken ct = default);
    Task<Result<ConsultationNoteResponse>> AddNoteAsync(int appointmentId, CompleteConsultationNoteRequest request, CancellationToken ct = default);
}
