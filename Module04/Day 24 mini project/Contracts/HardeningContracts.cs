namespace ClinicScheduling.Api.Contracts;

public sealed record BookAppointmentRequest(int TimeSlotId);
public sealed record AppointmentResponse(int Id, int PatientUserId, int TimeSlotId, string Status, bool GuardDegraded);

public sealed record TransitionStatusRequest(string TargetStatus);
public sealed record CreateNoteRequest(string Summary);
public sealed record NoteResponse(int Id, int AppointmentId, int AuthorDoctorUserId, string Summary, DateTimeOffset CreatedAtUtc);

public sealed record FeatureFlagsOptions
{
    // Both default to true/safe and can be switched off cleanly with zero configuration required.
    public bool AtomicConcurrencyGuardEnabled { get; set; } = true;
    public bool BackgroundAuditEnabled { get; set; } = true;
}

public interface ISlotConcurrencyGuard
{
    bool TryAcquireSlot(int slotId, out bool degradedUsed);
}

public interface IBackgroundAuditQueue
{
    // Off-request enqueue only — never performs I/O or blocking work on the request thread
    void EnqueueAudit(string action, int actorUserId, int targetId);
}
