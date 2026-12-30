using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Threading.Channels;
using ClinicScheduling.Capstone.Common;
using ClinicScheduling.Capstone.Contracts;
using ClinicScheduling.Capstone.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ClinicScheduling.Capstone.Infrastructure;

public sealed class FakeBackgroundAuditService(
    IOptions<CapstoneFeatureFlags> options,
    ILogger<FakeBackgroundAuditService> logger) : IBackgroundAuditQueue, IHostedService
{
    private readonly Channel<AuditEventItem> _channel = Channel.CreateBounded<AuditEventItem>(
        new BoundedChannelOptions(256) { FullMode = BoundedChannelFullMode.DropOldest });
    private CancellationTokenSource? _cts;
    private Task? _workerTask;

    public void EnqueueAudit(string action, int actorUserId, int targetId)
    {
        if (!options.Value.BackgroundAuditEnabled)
        {
            return;
        }

        _channel.Writer.TryWrite(new AuditEventItem(
            Guid.NewGuid(),
            action,
            actorUserId,
            targetId,
            DateTimeOffset.UtcNow
        ));
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _workerTask = Task.Run(() => ProcessLoopAsync(_cts.Token), CancellationToken.None);
        return Task.CompletedTask;
    }

    private async Task ProcessLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (await _channel.Reader.WaitToReadAsync(ct))
                {
                    while (_channel.Reader.TryRead(out var item))
                    {
                        // Log action and numeric IDs only — never tokens, passwords, emails, or clinical note text
                        logger.LogInformation("CapstoneAudit Action={Action} ActorId={ActorId} TargetId={TargetId}",
                            item.Action, item.ActorUserId, item.TargetId);
                    }
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _channel.Writer.TryComplete();
        _cts?.Cancel();
        if (_workerTask is not null)
        {
            await Task.WhenAny(_workerTask, Task.Delay(TimeSpan.FromSeconds(2), cancellationToken));
        }
    }
}

public sealed class CapstoneClinicStore(IOptions<CapstoneFeatureFlags> options) : ISlotConcurrencyGuard
{
    private readonly ConcurrentDictionary<int, User> _usersById = new();
    private readonly ConcurrentDictionary<string, int> _userIdsByEmail = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, RefreshTokenRecord> _refreshTokens = new();
    private readonly ConcurrentDictionary<int, TimeSlot> _slots = new();
    private readonly ConcurrentDictionary<int, Appointment> _appointments = new();
    private readonly ConcurrentDictionary<int, ConsultationNote> _notes = new();
    private readonly ConcurrentDictionary<int, object> _slotLocks = new();
    private readonly PasswordHasher<User> _passwordHasher = new();

    private int _userSeq = 10;
    private int _slotSeq = 10;
    private int _apptSeq = 100;
    private int _noteSeq = 200;

    public CapstoneClinicStore() : this(Microsoft.Extensions.Options.Options.Create(new CapstoneFeatureFlags()))
    {
    }

    public void SeedDefaults()
    {
        SeedUser(1, "selam.bekele@clinic.et", "Patient", "Selam Bekele", "ClinicPass!1");
        SeedUser(2, "dawit.tadesse@clinic.et", "Patient", "Dawit Tadesse", "ClinicPass!2");
        SeedUser(3, "tigist.haile@clinic.et", "Nurse", "Tigist Haile", "ClinicPass!3");
        SeedUser(4, "mulugeta.birru@clinic.et", "Nurse", "Mulugeta Birru", "ClinicPass!4");
        SeedUser(5, "dr.yohannes.girma@clinic.et", "Doctor", "Dr. Yohannes Girma", "ClinicPass!5");
        SeedUser(6, "dr.rahel.mekonnen@clinic.et", "Doctor", "Dr. Rahel Mekonnen", "ClinicPass!6");

        var now = DateTimeOffset.UtcNow.AddHours(2);
        _slots[1] = new TimeSlot(1, 5, now, now.AddMinutes(30), false, [1]);
        _slots[2] = new TimeSlot(2, 6, now.AddMinutes(30), now.AddHours(1), false, [1]);
        _appointments[1] = new Appointment(1, PatientUserId: 1, TimeSlotId: 99, Status: "Booked", RowVersion: [1]);
    }

    private void SeedUser(int id, string email, string role, string displayName, string plainPassword)
    {
        var placeholder = new User(id, email, string.Empty, role, displayName);
        var hash = _passwordHasher.HashPassword(placeholder, plainPassword);
        var user = placeholder with { PasswordHash = hash };
        _usersById[id] = user;
        _userIdsByEmail[email] = id;
    }

    public User? FindUserByEmail(string email)
        => _userIdsByEmail.TryGetValue(email.Trim(), out var id) && _usersById.TryGetValue(id, out var u) ? u : null;

    public User? FindUserById(int id)
        => _usersById.TryGetValue(id, out var u) ? u : null;

    public bool VerifyPassword(User user, string plainPassword)
        => _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, plainPassword) != PasswordVerificationResult.Failed;

    public User CreatePatientAccount(string email, string plainPassword, string displayName)
    {
        var id = Interlocked.Increment(ref _userSeq);
        var placeholder = new User(id, email.Trim(), string.Empty, "Patient", displayName.Trim());
        var hash = _passwordHasher.HashPassword(placeholder, plainPassword);
        var created = placeholder with { PasswordHash = hash };
        _usersById[id] = created;
        _userIdsByEmail[created.Email] = id;
        return created;
    }

    public RefreshTokenRecord IssueRefreshToken(int userId)
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var record = new RefreshTokenRecord(raw, userId, DateTimeOffset.UtcNow.AddDays(7), IsUsed: false, IsRevoked: false);
        _refreshTokens[raw] = record;
        return record;
    }

    public bool RotateRefreshToken(string rawToken, out int userId, out RefreshTokenRecord? nextRecord)
    {
        userId = 0;
        nextRecord = null;
        if (!_refreshTokens.TryGetValue(rawToken, out var existing))
        {
            return false;
        }

        if (existing.IsUsed || existing.IsRevoked || existing.ExpiresAtUtc <= DateTimeOffset.UtcNow)
        {
            return false;
        }

        _refreshTokens[rawToken] = existing with { IsUsed = true };
        userId = existing.UserId;
        nextRecord = IssueRefreshToken(existing.UserId);
        return true;
    }

    public bool RevokeRefreshToken(string rawToken)
    {
        if (!_refreshTokens.TryGetValue(rawToken, out var existing))
        {
            return false;
        }

        _refreshTokens[rawToken] = existing with { IsRevoked = true };
        return true;
    }

    public bool TryAcquireSlot(int slotId, out bool degradedUsed)
    {
        degradedUsed = false;

        if (!options.Value.AtomicConcurrencyGuardEnabled)
        {
            degradedUsed = true;
            if (!_slots.TryGetValue(slotId, out var current))
            {
                return false;
            }
            _slots[slotId] = current with { IsBooked = true, RowVersion = [(byte)(current.RowVersion[0] + 1)] };
            return true;
        }

        var gate = _slotLocks.GetOrAdd(slotId, _ => new object());
        lock (gate)
        {
            if (!_slots.TryGetValue(slotId, out var current) || current.IsBooked)
            {
                return false;
            }
            _slots[slotId] = current with { IsBooked = true, RowVersion = [(byte)(current.RowVersion[0] + 1)] };
            return true;
        }
    }

    public PagedResult<TimeSlot> GetSlotsPaged(int page, int pageSize)
    {
        var safePage = page < 1 ? 1 : page;
        var safeSize = pageSize < 1 ? 10 : Math.Min(pageSize, 50);
        var ordered = _slots.Values.OrderBy(s => s.Id).ToList();
        return new PagedResult<TimeSlot>(ordered.Skip((safePage - 1) * safeSize).Take(safeSize).ToList(), safePage, safeSize, ordered.Count);
    }

    public TimeSlot? GetSlot(int id) => _slots.TryGetValue(id, out var s) ? s : null;

    public TimeSlot AddSlot(int doctorUserId, DateTimeOffset start, DateTimeOffset end)
    {
        var id = Interlocked.Increment(ref _slotSeq);
        var slot = new TimeSlot(id, doctorUserId, start, end, false, [1]);
        _slots[id] = slot;
        return slot;
    }

    public bool TryDeleteSlot(int slotId)
    {
        var gate = _slotLocks.GetOrAdd(slotId, _ => new object());
        lock (gate)
        {
            if (!_slots.TryGetValue(slotId, out var slot) || slot.IsBooked)
            {
                return false;
            }
            return _slots.TryRemove(slotId, out _);
        }
    }

    public PagedResult<Appointment> GetAppointmentsPaged(int callerUserId, string callerRole, int page, int pageSize)
    {
        var safePage = page < 1 ? 1 : page;
        var safeSize = pageSize < 1 ? 10 : Math.Min(pageSize, 50);
        var isStaff = string.Equals(callerRole, "Nurse", StringComparison.Ordinal) ||
                      string.Equals(callerRole, "Doctor", StringComparison.Ordinal);

        var filtered = _appointments.Values
            .Where(a => isStaff || a.PatientUserId == callerUserId)
            .OrderBy(a => a.Id)
            .ToList();

        return new PagedResult<Appointment>(filtered.Skip((safePage - 1) * safeSize).Take(safeSize).ToList(), safePage, safeSize, filtered.Count);
    }

    public Appointment? GetAppointment(int id) => _appointments.TryGetValue(id, out var a) ? a : null;

    public Appointment AddAppointment(int patientUserId, int slotId)
    {
        var id = Interlocked.Increment(ref _apptSeq);
        var appt = new Appointment(id, patientUserId, slotId, "Booked", [1]);
        _appointments[id] = appt;
        return appt;
    }

    public Appointment SaveAppointment(Appointment updated)
    {
        _appointments[updated.Id] = updated;
        return updated;
    }

    public ConsultationNote? GetNote(int appointmentId) => _notes.TryGetValue(appointmentId, out var n) ? n : null;

    public ConsultationNote AddNote(int appointmentId, int doctorUserId, string summary)
    {
        var id = Interlocked.Increment(ref _noteSeq);
        var note = new ConsultationNote(id, appointmentId, doctorUserId, summary, DateTimeOffset.UtcNow);
        _notes[appointmentId] = note;
        return note;
    }
}

public sealed class AuthService(CapstoneClinicStore store) : IAuthService
{
    public Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            string.IsNullOrWhiteSpace(request.DisplayName))
        {
            return Task.FromResult(Result<AuthResponse>.Failure(Errors.Validation));
        }

        if (store.FindUserByEmail(request.Email) is not null)
        {
            return Task.FromResult(Result<AuthResponse>.Failure(Errors.Conflict));
        }

        var user = store.CreatePatientAccount(request.Email, request.Password, request.DisplayName);
        var refresh = store.IssueRefreshToken(user.Id);
        return Task.FromResult(Result<AuthResponse>.Success(BuildAuthResponse(user, refresh.Token)));
    }

    public Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Task.FromResult(Result<AuthResponse>.Failure(Errors.Validation));
        }

        var user = store.FindUserByEmail(request.Email);
        if (user is null || !store.VerifyPassword(user, request.Password))
        {
            return Task.FromResult(Result<AuthResponse>.Failure(Errors.Unauthorized));
        }

        var refresh = store.IssueRefreshToken(user.Id);
        return Task.FromResult(Result<AuthResponse>.Success(BuildAuthResponse(user, refresh.Token)));
    }

    public Task<Result<AuthResponse>> RefreshAsync(RefreshRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return Task.FromResult(Result<AuthResponse>.Failure(Errors.Validation));
        }

        if (!store.RotateRefreshToken(request.RefreshToken, out var userId, out var nextRefresh) || nextRefresh is null)
        {
            return Task.FromResult(Result<AuthResponse>.Failure(Errors.Unauthorized));
        }

        var user = store.FindUserById(userId);
        if (user is null)
        {
            return Task.FromResult(Result<AuthResponse>.Failure(Errors.Unauthorized));
        }

        return Task.FromResult(Result<AuthResponse>.Success(BuildAuthResponse(user, nextRefresh.Token)));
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

    private static AuthResponse BuildAuthResponse(User user, string refreshToken)
    {
        var accessToken = $"clinic-jwt.{user.Id}.{user.Role}";
        return new AuthResponse(user.Id, user.Email, user.Role, user.DisplayName, accessToken, refreshToken);
    }
}

public sealed class ClinicCapstoneService(
    CapstoneClinicStore store,
    ISlotConcurrencyGuard guard,
    IBackgroundAuditQueue auditQueue) : IClinicCapstoneService
{
    public Task<Result<SlotResponse>> CreateSlotAsync(int callerUserId, string callerRole, CreateSlotRequest request, CancellationToken ct = default)
    {
        if (!string.Equals(callerRole, "Doctor", StringComparison.Ordinal))
        {
            return Task.FromResult(Result<SlotResponse>.Failure(Errors.Forbidden));
        }

        if (callerUserId <= 0 || request.EndsAtUtc <= request.StartsAtUtc)
        {
            return Task.FromResult(Result<SlotResponse>.Failure(Errors.Validation));
        }

        var created = store.AddSlot(callerUserId, request.StartsAtUtc, request.EndsAtUtc);
        auditQueue.EnqueueAudit("SlotCreated", callerUserId, created.Id);
        return Task.FromResult(Result<SlotResponse>.Success(new SlotResponse(created.Id, created.DoctorUserId, created.StartsAtUtc, created.EndsAtUtc, created.IsBooked)));
    }

    public Task<Result<PagedResult<SlotResponse>>> ListSlotsAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var paged = store.GetSlotsPaged(page, pageSize);
        var items = paged.Items.Select(s => new SlotResponse(s.Id, s.DoctorUserId, s.StartsAtUtc, s.EndsAtUtc, s.IsBooked)).ToList();
        return Task.FromResult(Result<PagedResult<SlotResponse>>.Success(new PagedResult<SlotResponse>(items, paged.Page, paged.PageSize, paged.TotalCount)));
    }

    public Task<Result<bool>> DeleteSlotAsync(int slotId, int callerUserId, string callerRole, CancellationToken ct = default)
    {
        if (!string.Equals(callerRole, "Doctor", StringComparison.Ordinal))
        {
            return Task.FromResult(Result<bool>.Failure(Errors.Forbidden));
        }

        var slot = store.GetSlot(slotId);
        if (slot is null)
        {
            return Task.FromResult(Result<bool>.Failure(Errors.NotFound));
        }

        if (slot.DoctorUserId != callerUserId)
        {
            return Task.FromResult(Result<bool>.Failure(Errors.Forbidden));
        }

        if (!store.TryDeleteSlot(slotId))
        {
            return Task.FromResult(Result<bool>.Failure(Errors.Conflict));
        }

        auditQueue.EnqueueAudit("SlotDeleted", callerUserId, slotId);
        return Task.FromResult(Result<bool>.Success(true));
    }

    public Task<Result<AppointmentResponse>> BookAppointmentAsync(int callerUserId, string callerRole, BookAppointmentRequest request, CancellationToken ct = default)
    {
        if (!string.Equals(callerRole, "Patient", StringComparison.Ordinal))
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.Forbidden));
        }

        if (request.TimeSlotId <= 0)
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.Validation));
        }

        var slot = store.GetSlot(request.TimeSlotId);
        if (slot is null)
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.NotFound));
        }

        if (!guard.TryAcquireSlot(request.TimeSlotId, out var degradedUsed))
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.Conflict));
        }

        var appt = store.AddAppointment(callerUserId, request.TimeSlotId);
        auditQueue.EnqueueAudit("AppointmentBooked", callerUserId, appt.Id);
        return Task.FromResult(Result<AppointmentResponse>.Success(new AppointmentResponse(appt.Id, appt.PatientUserId, appt.TimeSlotId, appt.Status, degradedUsed)));
    }

    public Task<Result<PagedResult<AppointmentResponse>>> ListAppointmentsAsync(int callerUserId, string callerRole, int page, int pageSize, CancellationToken ct = default)
    {
        var paged = store.GetAppointmentsPaged(callerUserId, callerRole, page, pageSize);
        var items = paged.Items.Select(a => new AppointmentResponse(a.Id, a.PatientUserId, a.TimeSlotId, a.Status, false)).ToList();
        return Task.FromResult(Result<PagedResult<AppointmentResponse>>.Success(new PagedResult<AppointmentResponse>(items, paged.Page, paged.PageSize, paged.TotalCount)));
    }

    public Task<Result<AppointmentResponse>> GetAppointmentAsync(int appointmentId, int callerUserId, string callerRole, CancellationToken ct = default)
    {
        var appt = store.GetAppointment(appointmentId);
        if (appt is null)
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.NotFound));
        }

        var isStaff = string.Equals(callerRole, "Nurse", StringComparison.Ordinal) ||
                      string.Equals(callerRole, "Doctor", StringComparison.Ordinal);

        if (!isStaff && appt.PatientUserId != callerUserId)
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.Forbidden));
        }

        return Task.FromResult(Result<AppointmentResponse>.Success(new AppointmentResponse(appt.Id, appt.PatientUserId, appt.TimeSlotId, appt.Status, false)));
    }

    public Task<Result<AppointmentResponse>> TransitionStatusAsync(int appointmentId, int callerUserId, string callerRole, TransitionStatusRequest request, CancellationToken ct = default)
    {
        var appt = store.GetAppointment(appointmentId);
        if (appt is null)
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.NotFound));
        }

        var isStaff = string.Equals(callerRole, "Nurse", StringComparison.Ordinal) ||
                      string.Equals(callerRole, "Doctor", StringComparison.Ordinal);
        var isOwnerPatient = string.Equals(callerRole, "Patient", StringComparison.Ordinal) && appt.PatientUserId == callerUserId;

        if (!isStaff && !isOwnerPatient)
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.Forbidden));
        }

        var next = request.TargetStatus?.Trim() ?? string.Empty;
        var allowed = (appt.Status, next, callerRole, isOwnerPatient) switch
        {
            ("Booked", "CheckedIn", "Nurse" or "Doctor", _) => true,
            ("Booked", "Cancelled", _, true) or ("Booked", "Cancelled", "Nurse" or "Doctor", _) => true,
            ("CheckedIn", "Triaged", "Nurse", _) => true,
            ("CheckedIn", "Cancelled", "Nurse" or "Doctor", _) => true,
            ("Triaged", "Completed", "Doctor", _) => true,
            _ => false
        };

        if (!allowed)
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.Conflict));
        }

        var updated = store.SaveAppointment(appt with { Status = next, RowVersion = [(byte)(appt.RowVersion[0] + 1)] });
        auditQueue.EnqueueAudit("StatusTransitioned", callerUserId, updated.Id);
        return Task.FromResult(Result<AppointmentResponse>.Success(new AppointmentResponse(updated.Id, updated.PatientUserId, updated.TimeSlotId, updated.Status, false)));
    }

    public Task<Result<NoteResponse>> CreateNoteAsync(int appointmentId, int callerUserId, string callerRole, CreateNoteRequest request, CancellationToken ct = default)
    {
        if (!string.Equals(callerRole, "Doctor", StringComparison.Ordinal))
        {
            return Task.FromResult(Result<NoteResponse>.Failure(Errors.Forbidden));
        }

        if (string.IsNullOrWhiteSpace(request.Summary))
        {
            return Task.FromResult(Result<NoteResponse>.Failure(Errors.Validation));
        }

        var appt = store.GetAppointment(appointmentId);
        if (appt is null)
        {
            return Task.FromResult(Result<NoteResponse>.Failure(Errors.NotFound));
        }

        if (!string.Equals(appt.Status, "Completed", StringComparison.Ordinal) || store.GetNote(appointmentId) is not null)
        {
            return Task.FromResult(Result<NoteResponse>.Failure(Errors.Conflict));
        }

        var note = store.AddNote(appointmentId, callerUserId, request.Summary.Trim());
        auditQueue.EnqueueAudit("NoteCreated", callerUserId, appt.Id);
        return Task.FromResult(Result<NoteResponse>.Success(new NoteResponse(note.Id, note.AppointmentId, note.AuthorDoctorUserId, note.Summary, note.CreatedAtUtc)));
    }

    public Task<Result<NoteResponse>> GetNoteAsync(int appointmentId, int callerUserId, string callerRole, CancellationToken ct = default)
    {
        var appt = store.GetAppointment(appointmentId);
        if (appt is null)
        {
            return Task.FromResult(Result<NoteResponse>.Failure(Errors.NotFound));
        }

        var isStaff = string.Equals(callerRole, "Nurse", StringComparison.Ordinal) ||
                      string.Equals(callerRole, "Doctor", StringComparison.Ordinal);

        if (!isStaff && appt.PatientUserId != callerUserId)
        {
            return Task.FromResult(Result<NoteResponse>.Failure(Errors.Forbidden));
        }

        var note = store.GetNote(appointmentId);
        if (note is null)
        {
            return Task.FromResult(Result<NoteResponse>.Failure(Errors.NotFound));
        }

        return Task.FromResult(Result<NoteResponse>.Success(new NoteResponse(note.Id, note.AppointmentId, note.AuthorDoctorUserId, note.Summary, note.CreatedAtUtc)));
    }
}
