namespace ClinicScheduling.Api.Domain;

public sealed record User(
    int Id,
    string Email,
    string Role,
    string DisplayName
);

// No entity holds a collection property.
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
