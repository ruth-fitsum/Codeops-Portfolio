using ClinicScheduling.Api.Domain;

namespace ClinicScheduling.Api.Contracts;

public sealed record CreateSlotRequest(DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc);
public sealed record SlotResponse(int Id, int DoctorUserId, DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc, bool IsBooked);

public sealed record BookAppointmentRequest(int TimeSlotId);
public sealed record AppointmentResponse(int Id, int PatientUserId, int TimeSlotId, string Status);

public sealed record TransitionStatusRequest(string TargetStatus);
public sealed record CreateNoteRequest(string Summary);
public sealed record NoteResponse(int Id, int AppointmentId, int AuthorDoctorUserId, string Summary, DateTimeOffset CreatedAtUtc);

public sealed record AuditLogOptions
{
    public bool Enabled { get; set; } = true;
}

public interface IAuditLogger
{
    Task RecordAsync(string action, int actorUserId, int targetId, CancellationToken ct = default);
}

public interface IConcurrencyGuard
{
    bool IsEnabled { get; }
    bool TryAcquireSlot(int slotId, out TimeSlot updated);
}
