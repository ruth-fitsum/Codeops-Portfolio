using ClinicScheduling.Api.Common;

namespace ClinicScheduling.Api.Contracts;

// RegisterRequest intentionally omits any Role property so callers cannot self-assign elevated roles.
public sealed record RegisterRequest(string Email, string Password, string DisplayName);
public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshTokenRequest(string RefreshToken);
public sealed record LogoutRequest(string RefreshToken);

public sealed record AuthTokenResponse(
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
public sealed record AppointmentResponse(int Id, int PatientUserId, int TimeSlotId, string Status);

public interface IAuthService
{
    Task<Result<AuthTokenResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<Result<AuthTokenResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<Result<AuthTokenResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken ct = default);
    Task<Result<bool>> LogoutAsync(LogoutRequest request, CancellationToken ct = default);
}

public interface IAppointmentAccessService
{
    Task<Result<AppointmentResponse>> GetByIdAsync(int appointmentId, int callerUserId, string callerRole, CancellationToken ct = default);
    Task<Result<AppointmentResponse>> CancelAsync(int appointmentId, int callerUserId, string callerRole, CancellationToken ct = default);
}
