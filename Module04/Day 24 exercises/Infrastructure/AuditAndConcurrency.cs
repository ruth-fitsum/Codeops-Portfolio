using System.Collections.Concurrent;
using ClinicScheduling.Api.Contracts;
using ClinicScheduling.Api.Domain;
using Microsoft.Extensions.Options;

namespace ClinicScheduling.Api.Infrastructure;

// Fake default implementation of IAuditLogger that can be toggled off via AuditLog:Enabled = false
public sealed class FakeAuditLogger(
    IOptions<AuditLogOptions> options,
    ILogger<FakeAuditLogger> logger) : IAuditLogger
{
    private readonly ConcurrentBag<AuditEntry> _entries = [];

    public Task RecordAsync(string action, int actorUserId, int targetId, CancellationToken ct = default)
    {
        if (!options.Value.Enabled)
        {
            return Task.CompletedTask;
        }

        var entry = new AuditEntry(Guid.NewGuid(), action, actorUserId, targetId, DateTimeOffset.UtcNow);
        _entries.Add(entry);
        // Log structured metadata only — never tokens, passwords, emails, or clinical note text
        logger.LogInformation("AuditRecorded Action={Action} ActorId={ActorId} TargetId={TargetId}",
            entry.Action, entry.ActorUserId, entry.TargetId);
        return Task.CompletedTask;
    }
}

public sealed class ClinicHardeningStore : IConcurrencyGuard
{
    private readonly ConcurrentDictionary<int, TimeSlot> _slots = new();
    private readonly ConcurrentDictionary<int, Appointment> _appointments = new();
    private readonly ConcurrentDictionary<int, ConsultationNote> _notes = new();
    private readonly ConcurrentDictionary<int, object> _slotLocks = new();
    private int _slotSeq = 10;
    private int _apptSeq = 100;
    private int _noteSeq = 200;

    public bool IsEnabled { get; set; } = true;

    public ClinicHardeningStore()
    {
        var now = DateTimeOffset.UtcNow.AddHours(2);
        _slots[1] = new TimeSlot(1, 5, now, now.AddMinutes(30), false, [1]);
        _slots[2] = new TimeSlot(2, 6, now.AddMinutes(30), now.AddHours(1), false, [1]);
        _appointments[1] = new Appointment(1, PatientUserId: 1, TimeSlotId: 99, Status: "Completed", RowVersion: [1]);
    }

    public bool TryAcquireSlot(int slotId, out TimeSlot updated)
    {
        if (!IsEnabled)
        {
            // When concurrency guard is switched off during failure/drill mode, check-and-set is non-atomic
            if (!_slots.TryGetValue(slotId, out var current))
            {
                updated = default!;
                return false;
            }
            updated = current with { IsBooked = true, RowVersion = [(byte)(current.RowVersion[0] + 1)] };
            _slots[slotId] = updated;
            return true;
        }

        var gate = _slotLocks.GetOrAdd(slotId, _ => new object());
        lock (gate)
        {
            if (!_slots.TryGetValue(slotId, out var current) || current.IsBooked)
            {
                updated = default!;
                return false;
            }
            updated = current with { IsBooked = true, RowVersion = [(byte)(current.RowVersion[0] + 1)] };
            _slots[slotId] = updated;
            return true;
        }
    }

    public Appointment CreateBookedAppointment(int patientUserId, int slotId)
    {
        var id = Interlocked.Increment(ref _apptSeq);
        var appt = new Appointment(id, patientUserId, slotId, "Booked", [1]);
        _appointments[id] = appt;
        return appt;
    }

    public Appointment? GetAppointment(int id) => _appointments.TryGetValue(id, out var a) ? a : null;

    public Appointment TransitionAppointment(Appointment current, string targetStatus)
    {
        var updated = current with { Status = targetStatus, RowVersion = [(byte)(current.RowVersion[0] + 1)] };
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
