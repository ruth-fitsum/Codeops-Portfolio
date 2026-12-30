using System.Collections.Concurrent;
using System.Threading.Channels;
using ClinicScheduling.Api.Contracts;
using ClinicScheduling.Api.Domain;
using Microsoft.Extensions.Options;

namespace ClinicScheduling.Api.Infrastructure;

// Bounded non-blocking queue + fake background worker with feature flag (no work on request thread)
public sealed class FakeBackgroundAuditService(
    IOptions<FeatureFlagsOptions> options,
    ILogger<FakeBackgroundAuditService> logger) : IBackgroundAuditQueue, IHostedService
{
    private readonly Channel<AuditDispatchItem> _channel = Channel.CreateBounded<AuditDispatchItem>(
        new BoundedChannelOptions(256) { FullMode = BoundedChannelFullMode.DropOldest });
    private CancellationTokenSource? _cts;
    private Task? _workerTask;

    public void EnqueueAudit(string action, int actorUserId, int targetId)
    {
        if (!options.Value.BackgroundAuditEnabled)
        {
            return;
        }

        _channel.Writer.TryWrite(new AuditDispatchItem(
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
                        logger.LogInformation("AuditDispatched Action={Action} ActorId={ActorId} TargetId={TargetId}",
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

public sealed class ClinicStoreAndConcurrencyGuard(IOptions<FeatureFlagsOptions> options) : ISlotConcurrencyGuard
{
    private readonly ConcurrentDictionary<int, TimeSlot> _slots = new();
    private readonly ConcurrentDictionary<int, Appointment> _appointments = new();
    private readonly ConcurrentDictionary<int, ConsultationNote> _notes = new();
    private readonly ConcurrentDictionary<int, object> _slotLocks = new();
    private int _apptSeq = 100;
    private int _noteSeq = 200;

    public ClinicStoreAndConcurrencyGuard() : this(Microsoft.Extensions.Options.Options.Create(new FeatureFlagsOptions()))
    {
    }

    public void SeedDefaults()
    {
        var now = DateTimeOffset.UtcNow.AddHours(2);
        _slots[1] = new TimeSlot(1, 5, now, now.AddMinutes(30), false, [1]);
        _slots[2] = new TimeSlot(2, 6, now.AddMinutes(30), now.AddHours(1), false, [1]);
        _appointments[1] = new Appointment(1, PatientUserId: 1, TimeSlotId: 99, Status: "Completed", RowVersion: [1]);
    }

    public bool TryAcquireSlot(int slotId, out bool degradedUsed)
    {
        degradedUsed = false;

        if (!options.Value.AtomicConcurrencyGuardEnabled)
        {
            // Degradation path when atomic guard flag is off: single-step state update still keeps endpoints working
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

    public Appointment CreateAppointment(int patientUserId, int slotId)
    {
        var id = Interlocked.Increment(ref _apptSeq);
        var appt = new Appointment(id, patientUserId, slotId, "Booked", [1]);
        _appointments[id] = appt;
        return appt;
    }

    public Appointment? GetAppointment(int id) => _appointments.TryGetValue(id, out var a) ? a : null;

    public Appointment SaveAppointment(Appointment appt)
    {
        _appointments[appt.Id] = appt;
        return appt;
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
