using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Authentication;

// A deliberately simple local-learning scheme so the authentication/authorization
// ordering exercise has a protected endpoint. Do not use this demo scheme in production.
public sealed class DemoHeaderAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "DemoHeader";
    private const string DemoToken = "day9-demo-token";

    public DemoHeaderAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authorization = Request.Headers["Authorization"].ToString();
        if (!authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.NoResult());

        var token = authorization["Bearer ".Length..].Trim();
        if (!string.Equals(token, DemoToken, StringComparison.Ordinal))
            return Task.FromResult(AuthenticateResult.Fail("Invalid demo bearer token."));

        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, "day9-user"), new Claim(ClaimTypes.Name, "Day9 Demo User") };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
