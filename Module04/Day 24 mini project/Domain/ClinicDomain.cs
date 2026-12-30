namespace ClinicScheduling.Api.Domain;

// Pure domain entities: no framework attributes and no navigation collection properties.
public sealed record User(
    int Id,
    string Email,
    string PasswordHash,
    string Role,
    string DisplayName
);

public sealed record TimeSlot(
    int Id,
    int DoctorUserId,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    bool IsBooked,
    byte[] RowVersion
);

public sealed record Appointment(
    int Id,
    int PatientUserId,
    int TimeSlotId,
    string Status,
    byte[] RowVersion
);

public sealed record ConsultationNote(
    int Id,
    int AppointmentId,
    int AuthorDoctorUserId,
    string Summary,
    DateTimeOffset CreatedAtUtc
);

public sealed record AuditDispatchItem(
    Guid EventId,
    string Action,
    int ActorUserId,
    int TargetId,
    DateTimeOffset OccurredAtUtc
);
