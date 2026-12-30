namespace AddisEats.Api.Services;

// Captures the time once when the service instance is constructed.
public sealed class CapturedClock : IClock
{
    private readonly DateTime _capturedUtc = DateTime.UtcNow;
    public DateTime UtcNow => _capturedUtc;
}
