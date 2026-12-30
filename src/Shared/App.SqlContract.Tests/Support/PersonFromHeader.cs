using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace App.SqlContract.Tests.Support;

public sealed class PersonOptions : AuthenticationSchemeOptions;

/// <summary>Believes everybody. The library does not care how a person signs in.</summary>
public sealed class PersonFromHeader(IOptionsMonitor<PersonOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<PersonOptions>(options, logger, encoder)
{
    public const string Header = "X-Person";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Headers[Header].ToString() is not { Length: > 0 } person)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, person)], Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(new(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}
