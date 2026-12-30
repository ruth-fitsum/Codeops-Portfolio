using System.Collections.Concurrent;
using ClinicScheduling.Api.Common;
using ClinicScheduling.Api.Contracts;
using ClinicScheduling.Api.Domain;

namespace ClinicScheduling.Api.Infrastructure;

public static class PagingClamp
{
    public const int MaxPageSize = 50;

    public static (int Page, int PageSize) Normalize(int page, int pageSize)
    {
        var safePage = page < 1 ? 1 : page;
        var safeSize = pageSize < 1 ? 10 : Math.Min(pageSize, MaxPageSize);
        return (safePage, safeSize);
    }
}

public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<int, User> _users = new();

    public InMemoryUserRepository()
    {
        // Two users per role: Patient, Nurse, Doctor (Ethiopian names)
        User[] seed =
        [
            new(1, "selam.bekele@clinic.et", "Patient", "Selam Bekele"),
            new(2, "dawit.tadesse@clinic.et", "Patient", "Dawit Tadesse"),
            new(3, "tigist.haile@clinic.et", "Nurse", "Tigist Haile"),
            new(4, "mulugeta.birru@clinic.et", "Nurse", "Mulugeta Birru"),
            new(5, "dr.yohannes.girma@clinic.et", "Doctor", "Dr. Yohannes Girma"),
            new(6, "dr.rahel.mekonnen@clinic.et", "Doctor", "Dr. Rahel Mekonnen")
        ];

        foreach (var u in seed)
        {
            _users[u.Id] = u;
        }
    }

    public Task<PagedResult<User>> GetUsersPagedAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var (p, s) = PagingClamp.Normalize(page, pageSize);
        var ordered = _users.Values.OrderBy(u => u.Id).ToList();
        var items = ordered.Skip((p - 1) * s).Take(s).ToList();
        return Task.FromResult(new PagedResult<User>(items, p, s, ordered.Count));
    }

    public Task<User?> GetByIdAsync(int id, CancellationToken ct = default)
        => Task.FromResult(_users.TryGetValue(id, out var u) ? u : null);
}

public sealed class InMemorySlotRepository : ISlotRepository
{
    private readonly ConcurrentDictionary<int, TimeSlot> _slots = new();
    private readonly ConcurrentDictionary<int, object> _locks = new();
    private int _seq = 10;

    public InMemorySlotRepository()
    {
        var baseTime = DateTimeOffset.UtcNow.AddHours(3);
        TimeSlot[] seed =
        [
            new(1, 5, baseTime, baseTime.AddMinutes(30), false, [1]),
            new(2, 5, baseTime.AddMinutes(30), baseTime.AddHours(1), false, [1]),
            new(3, 6, baseTime.AddHours(1), baseTime.AddHours(1.5), false, [1])
        ];

        foreach (var slot in seed)
        {
            _slots[slot.Id] = slot;
        }
    }

    public Task<PagedResult<TimeSlot>> GetOpenSlotsPagedAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var (p, s) = PagingClamp.Normalize(page, pageSize);
        var ordered = _slots.Values
            .Where(slot => !slot.IsBooked)
            .OrderBy(slot => slot.StartsAtUtc)
            .ThenBy(slot => slot.Id)
            .ToList();
        var items = ordered.Skip((p - 1) * s).Take(s).ToList();
        return Task.FromResult(new PagedResult<TimeSlot>(items, p, s, ordered.Count));
    }

    public Task<TimeSlot?> GetByIdAsync(int id, CancellationToken ct = default)
        => Task.FromResult(_slots.TryGetValue(id, out var s) ? s : null);

    public Task<TimeSlot> AddAsync(int doctorUserId, DateTimeOffset startsAtUtc, DateTimeOffset endsAtUtc, CancellationToken ct = default)
    {
        var id = Interlocked.Increment(ref _seq);
        var created = new TimeSlot(id, doctorUserId, startsAtUtc, endsAtUtc, false, [1]);
        _slots[id] = created;
        return Task.FromResult(created);
    }

    public Task<bool> TryBookSlotAsync(int slotId, CancellationToken ct = default)
    {
        var gate = _locks.GetOrAdd(slotId, _ => new object());
        lock (gate)
        {
            if (!_slots.TryGetValue(slotId, out var current) || current.IsBooked)
            {
                return Task.FromResult(false);
            }

            _slots[slotId] = current with
            {
                IsBooked = true,
                RowVersion = [(byte)(current.RowVersion[0] + 1)]
            };
            return Task.FromResult(true);
        }
    }
}

public sealed class InMemoryAppointmentRepository : IAppointmentRepository
{
    private readonly ConcurrentDictionary<int, Appointment> _appointments = new();
    private int _seq = 100;

    public InMemoryAppointmentRepository()
    {
        var completedAppt = new Appointment(1, 1, 99, "Completed", [1]);
        _appointments[completedAppt.Id] = completedAppt;
    }

    public Task<PagedResult<Appointment>> GetAppointmentsPagedAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var (p, s) = PagingClamp.Normalize(page, pageSize);
        var ordered = _appointments.Values.OrderBy(a => a.Id).ToList();
        var items = ordered.Skip((p - 1) * s).Take(s).ToList();
        return Task.FromResult(new PagedResult<Appointment>(items, p, s, ordered.Count));
    }

    public Task<Appointment?> GetByIdAsync(int id, CancellationToken ct = default)
        => Task.FromResult(_appointments.TryGetValue(id, out var a) ? a : null);

    public Task<Appointment> AddAsync(int patientUserId, int timeSlotId, string status, CancellationToken ct = default)
    {
        var id = Interlocked.Increment(ref _seq);
        var created = new Appointment(id, patientUserId, timeSlotId, status, [1]);
        _appointments[id] = created;
        return Task.FromResult(created);
    }

    public Task<Appointment> UpdateStatusAsync(int id, string status, CancellationToken ct = default)
    {
        var current = _appointments[id];
        var updated = current with { Status = status, RowVersion = [(byte)(current.RowVersion[0] + 1)] };
        _appointments[id] = updated;
        return Task.FromResult(updated);
    }
}

public sealed class InMemoryNoteRepository : INoteRepository
{
    private readonly ConcurrentDictionary<int, ConsultationNote> _notes = new();
    private int _seq = 200;

    public Task<ConsultationNote?> GetByAppointmentIdAsync(int appointmentId, CancellationToken ct = default)
        => Task.FromResult(_notes.TryGetValue(appointmentId, out var n) ? n : null);

    public Task<ConsultationNote> AddAsync(int appointmentId, int doctorUserId, string summary, CancellationToken ct = default)
    {
        var id = Interlocked.Increment(ref _seq);
        var note = new ConsultationNote(id, appointmentId, doctorUserId, summary, DateTimeOffset.UtcNow);
        _notes[appointmentId] = note;
        return Task.FromResult(note);
    }
}

public sealed class SlotService(ISlotRepository slotRepository, IUserRepository userRepository) : ISlotService
{
    public async Task<Result<PagedResult<SlotResponse>>> GetOpenSlotsAsync(int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 0 || pageSize < 0)
        {
            return Result<PagedResult<SlotResponse>>.Failure(Errors.Validation);
        }

        var paged = await slotRepository.GetOpenSlotsPagedAsync(page, pageSize, ct);
        var dtos = paged.Items.Select(MapToResponse).ToList();
        return Result<PagedResult<SlotResponse>>.Success(
            new PagedResult<SlotResponse>(dtos, paged.Page, paged.PageSize, paged.TotalCount));
    }

    public async Task<Result<SlotResponse>> CreateSlotAsync(CreateSlotRequest request, CancellationToken ct = default)
    {
        // Guard 1 (cheapest): input validation
        if (request.DoctorUserId <= 0 || request.EndsAtUtc <= request.StartsAtUtc)
        {
            return Result<SlotResponse>.Failure(Errors.Validation);
        }

        // Guard 2: doctor existence check
        var doctor = await userRepository.GetByIdAsync(request.DoctorUserId, ct);
        if (doctor is null)
        {
            return Result<SlotResponse>.Failure(Errors.NotFound);
        }

        // Guard 3: role invariant
        if (!string.Equals(doctor.Role, "Doctor", StringComparison.Ordinal))
        {
            return Result<SlotResponse>.Failure(Errors.Forbidden);
        }

        var created = await slotRepository.AddAsync(request.DoctorUserId, request.StartsAtUtc, request.EndsAtUtc, ct);
        return Result<SlotResponse>.Success(MapToResponse(created));
    }

    private static SlotResponse MapToResponse(TimeSlot s)
        => new(s.Id, s.DoctorUserId, s.StartsAtUtc, s.EndsAtUtc, s.IsBooked);
}

public sealed class AppointmentService(
    IAppointmentRepository appointmentRepository,
    ISlotRepository slotRepository,
    IUserRepository userRepository,
    INoteRepository noteRepository) : IAppointmentService
{
    public async Task<Result<AppointmentResponse>> BookAppointmentAsync(BookAppointmentRequest request, CancellationToken ct = default)
    {
        // Guard 1 (cheapest): input IDs
        if (request.PatientUserId <= 0 || request.TimeSlotId <= 0)
        {
            return Result<AppointmentResponse>.Failure(Errors.Validation);
        }

        // Guard 2: existence checks
        var patient = await userRepository.GetByIdAsync(request.PatientUserId, ct);
        var slot = await slotRepository.GetByIdAsync(request.TimeSlotId, ct);
        if (patient is null || slot is null)
        {
            return Result<AppointmentResponse>.Failure(Errors.NotFound);
        }

        // Guard 3: role invariant
        if (!string.Equals(patient.Role, "Patient", StringComparison.Ordinal))
        {
            return Result<AppointmentResponse>.Failure(Errors.Forbidden);
        }

        // Guard 4: slot availability invariant (single active appointment per slot)
        var booked = await slotRepository.TryBookSlotAsync(request.TimeSlotId, ct);
        if (!booked)
        {
            return Result<AppointmentResponse>.Failure(Errors.Conflict);
        }

        var appt = await appointmentRepository.AddAsync(request.PatientUserId, request.TimeSlotId, "Booked", ct);
        return Result<AppointmentResponse>.Success(MapToResponse(appt));
    }

    public async Task<Result<AppointmentTransitionResponse>> TransitionAsync(
        int appointmentId,
        TransitionAppointmentRequest request,
        CancellationToken ct = default)
    {
        if (appointmentId <= 0 || string.IsNullOrWhiteSpace(request.TargetStatus) || string.IsNullOrWhiteSpace(request.ActorRole))
        {
            return Result<AppointmentTransitionResponse>.Failure(Errors.Validation);
        }

        var appt = await appointmentRepository.GetByIdAsync(appointmentId, ct);
        if (appt is null)
        {
            return Result<AppointmentTransitionResponse>.Failure(Errors.NotFound);
        }

        if (!Enum.TryParse<AppointmentWorkflow.AppointmentState>(appt.Status, out var currentState) ||
            !Enum.TryParse<AppointmentWorkflow.AppointmentState>(request.TargetStatus, out var nextState))
        {
            return Result<AppointmentTransitionResponse>.Failure(Errors.Validation);
        }

        var transitionResult = AppointmentWorkflow.Transition(currentState, nextState, request.ActorRole);
        if (!transitionResult.IsSuccess)
        {
            return Result<AppointmentTransitionResponse>.Failure(transitionResult.Error!);
        }

        var updated = await appointmentRepository.UpdateStatusAsync(appointmentId, transitionResult.Value.ToString(), ct);
        return Result<AppointmentTransitionResponse>.Success(new AppointmentTransitionResponse(updated.Id, updated.Status));
    }

    public async Task<Result<ConsultationNoteResponse>> CreateNoteAsync(
        int appointmentId,
        CreateConsultationNoteRequest request,
        CancellationToken ct = default)
    {
        // Guard 1 (cheapest): input validation
        if (appointmentId <= 0 || request.DoctorUserId <= 0 || string.IsNullOrWhiteSpace(request.Summary))
        {
            return Result<ConsultationNoteResponse>.Failure(Errors.Validation);
        }

        // Guard 2: existence check
        var appt = await appointmentRepository.GetByIdAsync(appointmentId, ct);
        if (appt is null)
        {
            return Result<ConsultationNoteResponse>.Failure(Errors.NotFound);
        }

        // Guard 3: appointment must be Completed and have at most one note
        var existingNote = await noteRepository.GetByAppointmentIdAsync(appointmentId, ct);
        if (!string.Equals(appt.Status, "Completed", StringComparison.Ordinal) || existingNote is not null)
        {
            return Result<ConsultationNoteResponse>.Failure(Errors.Conflict);
        }

        var created = await noteRepository.AddAsync(appointmentId, request.DoctorUserId, request.Summary.Trim(), ct);
        return Result<ConsultationNoteResponse>.Success(
            new ConsultationNoteResponse(created.Id, created.AppointmentId, created.AuthorDoctorUserId, created.Summary, created.CreatedAtUtc));
    }

    private static AppointmentResponse MapToResponse(Appointment a)
        => new(a.Id, a.PatientUserId, a.TimeSlotId, a.Status);
}
