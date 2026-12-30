using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using ClinicScheduling.Api.Common;
using ClinicScheduling.Api.Contracts;
using ClinicScheduling.Api.Domain;

namespace ClinicScheduling.Api.Infrastructure;

public sealed class AuthAndAccessStore
{
    private readonly ConcurrentDictionary<string, User> _usersByEmail = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<int, User> _usersById = new();
    private readonly ConcurrentDictionary<string, int> _refreshTokens = new();
    private readonly ConcurrentDictionary<int, Appointment> _appointments = new();
    private int _userSeq = 10;
    private int _apptSeq = 100;

    public AuthAndAccessStore()
    {
        User[] seed =
        [
            new(1, "selam.bekele@clinic.et", Hash("ClinicPass!1"), "Patient", "Selam Bekele"),
            new(2, "dawit.tadesse@clinic.et", Hash("ClinicPass!2"), "Patient", "Dawit Tadesse"),
            new(3, "tigist.haile@clinic.et", Hash("ClinicPass!3"), "Nurse", "Tigist Haile"),
            new(4, "mulugeta.birru@clinic.et", Hash("ClinicPass!4"), "Nurse", "Mulugeta Birru"),
            new(5, "dr.yohannes.girma@clinic.et", Hash("ClinicPass!5"), "Doctor", "Dr. Yohannes Girma"),
            new(6, "dr.rahel.mekonnen@clinic.et", Hash("ClinicPass!6"), "Doctor", "Dr. Rahel Mekonnen")
        ];

        foreach (var user in seed)
        {
            _usersByEmail[user.Email] = user;
            _usersById[user.Id] = user;
        }

        var firstPatientOrder = new Appointment(1, PatientUserId: 1, TimeSlotId: 10, Status: "Booked", RowVersion: [1]);
        _appointments[firstPatientOrder.Id] = firstPatientOrder;
    }

    public static string Hash(string raw)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes);
    }

    public User? FindByEmail(string email)
        => _usersByEmail.TryGetValue(email, out var user) ? user : null;

    public User? FindById(int id)
        => _usersById.TryGetValue(id, out var user) ? user : null;

    public User AddPatient(string email, string password, string displayName)
    {
        var id = Interlocked.Increment(ref _userSeq);
        // Always assigns "Patient" role regardless of any client input
        var created = new User(id, email.Trim(), Hash(password), "Patient", displayName.Trim());
        _usersByEmail[created.Email] = created;
        _usersById[created.Id] = created;
        return created;
    }

    public string IssueRefreshToken(int userId)
    {
        var token = $"rt-{userId}-{Guid.NewGuid():N}";
        _refreshTokens[token] = userId;
        return token;
    }

    public bool TryConsumeRefreshToken(string token, out int userId)
        => _refreshTokens.TryRemove(token, out userId);

    public void RevokeRefreshToken(string token)
        => _refreshTokens.TryRemove(token, out _);

    public Appointment? GetAppointment(int id)
        => _appointments.TryGetValue(id, out var appt) ? appt : null;

    public Appointment SaveAppointment(Appointment updated)
    {
        _appointments[updated.Id] = updated;
        return updated;
    }
}

public sealed class AuthService(AuthAndAccessStore store) : IAuthService
{
    public Task<Result<AuthTokenResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            string.IsNullOrWhiteSpace(request.DisplayName))
        {
            return Task.FromResult(Result<AuthTokenResponse>.Failure(Errors.Validation));
        }

        if (store.FindByEmail(request.Email) is not null)
        {
            return Task.FromResult(Result<AuthTokenResponse>.Failure(Errors.Conflict));
        }

        var user = store.AddPatient(request.Email, request.Password, request.DisplayName);
        var refresh = store.IssueRefreshToken(user.Id);
        return Task.FromResult(Result<AuthTokenResponse>.Success(
            new AuthTokenResponse(user.Id, user.Email, user.Role, user.DisplayName, $"token-for-{user.Id}-{user.Role}", refresh)));
    }

    public Task<Result<AuthTokenResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Task.FromResult(Result<AuthTokenResponse>.Failure(Errors.Validation));
        }

        var user = store.FindByEmail(request.Email);
        if (user is null || !string.Equals(user.PasswordHash, AuthAndAccessStore.Hash(request.Password), StringComparison.Ordinal))
        {
            // Wrong password or unknown user returns 401
            return Task.FromResult(Result<AuthTokenResponse>.Failure(Errors.Unauthorized));
        }

        var refresh = store.IssueRefreshToken(user.Id);
        return Task.FromResult(Result<AuthTokenResponse>.Success(
            new AuthTokenResponse(user.Id, user.Email, user.Role, user.DisplayName, $"token-for-{user.Id}-{user.Role}", refresh)));
    }

    public Task<Result<AuthTokenResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return Task.FromResult(Result<AuthTokenResponse>.Failure(Errors.Validation));
        }

        if (!store.TryConsumeRefreshToken(request.RefreshToken, out var userId))
        {
            return Task.FromResult(Result<AuthTokenResponse>.Failure(Errors.Unauthorized));
        }

        var user = store.FindById(userId);
        if (user is null)
        {
            return Task.FromResult(Result<AuthTokenResponse>.Failure(Errors.Unauthorized));
        }

        var nextRefresh = store.IssueRefreshToken(user.Id);
        return Task.FromResult(Result<AuthTokenResponse>.Success(
            new AuthTokenResponse(user.Id, user.Email, user.Role, user.DisplayName, $"token-for-{user.Id}-{user.Role}", nextRefresh)));
    }

    public Task<Result<bool>> LogoutAsync(LogoutRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return Task.FromResult(Result<bool>.Failure(Errors.Validation));
        }

        store.RevokeRefreshToken(request.RefreshToken);
        return Task.FromResult(Result<bool>.Success(true));
    }
}

public sealed class AppointmentAccessService(AuthAndAccessStore store) : IAppointmentAccessService
{
    public Task<Result<AppointmentResponse>> GetByIdAsync(int appointmentId, int callerUserId, string callerRole, CancellationToken ct = default)
    {
        var appt = store.GetAppointment(appointmentId);
        if (appt is null)
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.NotFound));
        }

        var isStaff = string.Equals(callerRole, "Nurse", StringComparison.Ordinal) ||
                      string.Equals(callerRole, "Doctor", StringComparison.Ordinal);
        var isOwner = appt.PatientUserId == callerUserId;

        if (!isOwner && !isStaff)
        {
            // Second patient reading first patient's resource -> 403
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.Forbidden));
        }

        return Task.FromResult(Result<AppointmentResponse>.Success(
            new AppointmentResponse(appt.Id, appt.PatientUserId, appt.TimeSlotId, appt.Status)));
    }

    public Task<Result<AppointmentResponse>> CancelAsync(int appointmentId, int callerUserId, string callerRole, CancellationToken ct = default)
    {
        var appt = store.GetAppointment(appointmentId);
        if (appt is null)
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.NotFound));
        }

        var isStaff = string.Equals(callerRole, "Nurse", StringComparison.Ordinal) ||
                      string.Equals(callerRole, "Doctor", StringComparison.Ordinal);
        var isOwner = appt.PatientUserId == callerUserId;

        if (!isOwner && !isStaff)
        {
            // Second patient cancelling first patient's resource -> 403
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.Forbidden));
        }

        if (!string.Equals(appt.Status, "Booked", StringComparison.Ordinal))
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.Conflict));
        }

        var updated = store.SaveAppointment(appt with { Status = "Cancelled" });
        return Task.FromResult(Result<AppointmentResponse>.Success(
            new AppointmentResponse(updated.Id, updated.PatientUserId, updated.TimeSlotId, updated.Status)));
    }
}
