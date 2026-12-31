using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Studio.Shared.Sessions;

public static class SessionSetup
{
    extension(WebApplicationBuilder builder)
    {
        public void AddSessions(Action<SessionOptions> configure)
        {
            builder.Services.AddSingleton<SessionStore>();
            builder
                .Services.AddAuthentication(SessionAuthenticationHandler.SchemeName)
                .AddScheme<SessionOptions, SessionAuthenticationHandler>(
                    SessionAuthenticationHandler.SchemeName,
                    configure
                );
            builder.Services.AddAuthorization();
            // It comes with authentication and warns that its keys are lost with the container. Sessions are in the
            // database and nothing is protected with these keys.
            builder.Logging.AddFilter("Microsoft.AspNetCore.DataProtection", LogLevel.Error);
        }

        /// <summary>A service trusts only the header from the gateway, and nobody else can reach it.</summary>
        public void AddServiceSessions() => builder.AddSessions(options => options.ReadTokenHash = SessionHeader.Read);
    }

    extension<TBuilder>(TBuilder endpoints)
        where TBuilder : IEndpointConventionBuilder
    {
        /// <summary>Only an agent with the key of a person.</summary>
        public void RequireAgent() =>
            endpoints.RequireAuthorization(policy =>
                policy.RequireAuthenticatedUser().RequireAssertion(context => CurrentUser.IsByAgent(context.User))
            );

        /// <summary>The database says what the person may do. Nothing here knows the roles.</summary>
        public TBuilder RequirePermission(string permission) =>
            endpoints.RequireAuthorization(policy =>
                policy.RequireAuthenticatedUser().RequireAssertion(context => CurrentUser.Can(context.User, permission))
            );
    }
}
