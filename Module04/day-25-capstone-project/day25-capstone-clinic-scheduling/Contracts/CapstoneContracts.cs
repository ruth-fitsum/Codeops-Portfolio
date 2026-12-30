using ClinicScheduling.Capstone.Common;

namespace ClinicScheduling.Capstone.Contracts;

// No request DTO carries a Role property.
public sealed record RegisterRequest(string Email, string Password, string DisplayName);
public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshRequest(string RefreshToken);
public sealed record LogoutRequest(string RefreshToken);

public sealed record AuthResponse(
    int UserId,
    string Email,
    string Role,
    string DisplayName,
    string AccessToken,
    string RefreshToken
);

public sealed record CreateSlotRequest(DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc);
public sealed record SlotResponse(int Id, int DoctorUserId, DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc, bool IsBooked);

public sealed record BookAppointmentRequest(int TimeSlotId);
public sealed record AppointmentResponse(
    int Id,
    int PatientUserId,
    int TimeSlotId,
    string Status,
    bool GuardDegraded
);

public sealed record TransitionStatusRequest(string TargetStatus);
public sealed record CreateNoteRequest(string Summary);
public sealed record NoteResponse(
    int Id,
    int AppointmentId,
    int AuthorDoctorUserId,
    string Summary,
    DateTimeOffset CreatedAtUtc
);

public sealed record CapstoneFeatureFlags
{
    public bool AtomicConcurrencyGuardEnabled { get; set; } = true;
    public bool BackgroundAuditEnabled { get; set; } = true;
}

public interface IAuthService
{
    Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<Result<AuthResponse>> RefreshAsync(RefreshRequest request, CancellationToken ct = default);
    Task<Result<bool>> LogoutAsync(LogoutRequest request, CancellationToken ct = default);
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

public interface IClinicCapstoneService
{
    Task<Result<SlotResponse>> CreateSlotAsync(int callerUserId, string callerRole, CreateSlotRequest request, CancellationToken ct = default);
    Task<Result<PagedResult<SlotResponse>>> ListSlotsAsync(int page, int pageSize, CancellationToken ct = default);
    Task<Result<bool>> DeleteSlotAsync(int slotId, int callerUserId, string callerRole, CancellationToken ct = default);

    Task<Result<AppointmentResponse>> BookAppointmentAsync(int callerUserId, string callerRole, BookAppointmentRequest request, CancellationToken ct = default);
    Task<Result<PagedResult<AppointmentResponse>>> ListAppointmentsAsync(int callerUserId, string callerRole, int page, int pageSize, CancellationToken ct = default);
    Task<Result<AppointmentResponse>> GetAppointmentAsync(int appointmentId, int callerUserId, string callerRole, CancellationToken ct = default);
    Task<Result<AppointmentResponse>> TransitionStatusAsync(int appointmentId, int callerUserId, string callerRole, TransitionStatusRequest request, CancellationToken ct = default);

    Task<Result<NoteResponse>> CreateNoteAsync(int appointmentId, int callerUserId, string callerRole, CreateNoteRequest request, CancellationToken ct = default);
    Task<Result<NoteResponse>> GetNoteAsync(int appointmentId, int callerUserId, string callerRole, CancellationToken ct = default);
}
