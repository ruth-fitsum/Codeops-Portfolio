namespace AddisEats.Api.Services;

public sealed class RequestScopeProbe
{
    public Guid InstanceId { get; } = Guid.NewGuid();
}
