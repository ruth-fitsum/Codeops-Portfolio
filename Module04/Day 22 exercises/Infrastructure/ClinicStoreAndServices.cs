using System.Collections.Concurrent;
using ClinicScheduling.Api.Common;
using ClinicScheduling.Api.Contracts;
using ClinicScheduling.Api.Domain;

namespace ClinicScheduling.Api.Infrastructure;

public sealed class InMemoryClinicStore
{
    private readonly ConcurrentDictionary<int, TimeSlot> _slots = new();
    private readonly ConcurrentDictionary<int, Appointment> _appointments = new();
    private readonly ConcurrentDictionary<int, ConsultationNote> _notes = new();
    private readonly ConcurrentDictionary<int, object> _slotLocks = new();
    private int _slotSeq = 10;
    private int _appointmentSeq = 100;
    private int _noteSeq = 200;

    public InMemoryClinicStore()
    {
        var seedSlot = new TimeSlot(
            Id: 1,
            DoctorUserId: 10,
            StartsAtUtc: DateTimeOffset.UtcNow.AddHours(2),
            EndsAtUtc: DateTimeOffset.UtcNow.AddHours(2.5),
            IsBooked: false,
            RowVersion: [1]
        );
        _slots[seedSlot.Id] = seedSlot;
    }

    public object LockForSlot(int slotId) => _slotLocks.GetOrAdd(slotId, _ => new object());

    public TimeSlot AddSlot(int doctorUserId, DateTimeOffset startsAtUtc, DateTimeOffset endsAtUtc)
    {
        var id = Interlocked.Increment(ref _slotSeq);
        var slot = new TimeSlot(id, doctorUserId, startsAtUtc, endsAtUtc, false, [1]);
        _slots[id] = slot;
        return slot;
    }

    public TimeSlot? GetSlot(int slotId) => _slots.TryGetValue(slotId, out var s) ? s : null;

    public bool TryMarkSlotBooked(int slotId, out TimeSlot updatedSlot)
    {
        lock (LockForSlot(slotId))
        {
            if (!_slots.TryGetValue(slotId, out var current) || current.IsBooked)
            {
                updatedSlot = default!;
                return false;
            }

            updatedSlot = current with { IsBooked = true, RowVersion = [(byte)(current.RowVersion[0] + 1)] };
            _slots[slotId] = updatedSlot;
            return true;
        }
    }

    public PagedResult<TimeSlot> GetSlotsPaged(int page, int pageSize)
    {
        var all = _slots.Values.Where(s => !s.IsBooked).OrderBy(s => s.Id).ToList();
        var items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new PagedResult<TimeSlot>(items, page, pageSize, all.Count);
    }

    public Appointment AddAppointment(int patientUserId, int timeSlotId, string status)
    {
        var id = Interlocked.Increment(ref _appointmentSeq);
        var appt = new Appointment(id, patientUserId, timeSlotId, status, [1]);
        _appointments[id] = appt;
        return appt;
    }

    public Appointment? GetAppointment(int appointmentId)
        => _appointments.TryGetValue(appointmentId, out var a) ? a : null;

    public Appointment UpdateAppointmentStatus(int appointmentId, string newStatus)
    {
        var current = _appointments[appointmentId];
        var updated = current with { Status = newStatus, RowVersion = [(byte)(current.RowVersion[0] + 1)] };
        _appointments[appointmentId] = updated;
        return updated;
    }

    public bool HasNote(int appointmentId) => _notes.ContainsKey(appointmentId);

    public ConsultationNote AddNote(int appointmentId, int doctorUserId, string summary)
    {
        var id = Interlocked.Increment(ref _noteSeq);
        var note = new ConsultationNote(id, appointmentId, doctorUserId, summary, DateTimeOffset.UtcNow);
        _notes[appointmentId] = note;
        return note;
    }
}

public sealed class SlotService(InMemoryClinicStore store) : ISlotService
{
    public Task<Result<SlotResponse>> CreateSlotAsync(CreateSlotRequest request, CancellationToken ct = default)
    {
        // Guard 1 (cheapest): input/time-window check
        if (request.DoctorUserId <= 0 || request.EndsAtUtc <= request.StartsAtUtc)
        {
            return Task.FromResult(Result<SlotResponse>.Failure(Errors.Validation));
        }

        var created = store.AddSlot(request.DoctorUserId, request.StartsAtUtc, request.EndsAtUtc);
        return Task.FromResult(Result<SlotResponse>.Success(ToResponse(created)));
    }

    public Task<Result<PagedResult<SlotResponse>>> ListOpenSlotsAsync(int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            return Task.FromResult(Result<PagedResult<SlotResponse>>.Failure(Errors.Validation));
        }

        var paged = store.GetSlotsPaged(page, pageSize);
        var mapped = paged.Items.Select(ToResponse).ToList();
        return Task.FromResult(Result<PagedResult<SlotResponse>>.Success(
            new PagedResult<SlotResponse>(mapped, paged.Page, paged.PageSize, paged.TotalCount)));
    }

    private static SlotResponse ToResponse(TimeSlot slot)
        => new(slot.Id, slot.DoctorUserId, slot.StartsAtUtc, slot.EndsAtUtc, slot.IsBooked);
}

public sealed class AppointmentService(InMemoryClinicStore store) : IAppointmentService
{
    public Task<Result<AppointmentResponse>> BookAppointmentAsync(BookAppointmentRequest request, CancellationToken ct = default)
    {
        // Invariant guard 1 (cheapest): basic ID validation
        if (request.PatientUserId <= 0 || request.TimeSlotId <= 0)
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.Validation));
        }

        // Invariant guard 2 (lookup): slot must exist
        var slot = store.GetSlot(request.TimeSlotId);
        if (slot is null)
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.NotFound));
        }

        // Invariant guard 3 (concurrency/state): at most one active appointment per TimeSlot
        if (!store.TryMarkSlotBooked(request.TimeSlotId, out _))
        {
            return Task.FromResult(Result<AppointmentResponse>.Failure(Errors.Conflict));
        }

        var appt = store.AddAppointment(request.PatientUserId, request.TimeSlotId, "Booked");
        return Task.FromResult(Result<AppointmentResponse>.Success(
            new AppointmentResponse(appt.Id, appt.PatientUserId, appt.TimeSlotId, appt.Status)));
    }

    public Task<Result<ConsultationNoteResponse>> AddNoteAsync(
        int appointmentId,
        CompleteConsultationNoteRequest request,
        CancellationToken ct = default)
    {
        // Guard 1 (cheapest): argument check
        if (appointmentId <= 0 || request.DoctorUserId <= 0 || string.IsNullOrWhiteSpace(request.Summary))
        {
            return Task.FromResult(Result<ConsultationNoteResponse>.Failure(Errors.Validation));
        }

        // Guard 2 (lookup): appointment must exist
        var appt = store.GetAppointment(appointmentId);
        if (appt is null)
        {
            return Task.FromResult(Result<ConsultationNoteResponse>.Failure(Errors.NotFound));
        }

        // Guard 3 (state invariant): note requires Completed status and one note per appointment
        if (!string.Equals(appt.Status, "Completed", StringComparison.Ordinal) || store.HasNote(appointmentId))
        {
            return Task.FromResult(Result<ConsultationNoteResponse>.Failure(Errors.Conflict));
        }

        var note = store.AddNote(appointmentId, request.DoctorUserId, request.Summary.Trim());
        return Task.FromResult(Result<ConsultationNoteResponse>.Success(
            new ConsultationNoteResponse(note.Id, note.AppointmentId, note.AuthorDoctorUserId, note.Summary, note.CreatedAtUtc)));
    }
}
