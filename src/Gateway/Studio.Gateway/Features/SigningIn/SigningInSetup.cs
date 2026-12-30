using Microsoft.AspNetCore.Mvc;

namespace Studio.Gateway.Features.SigningIn;

internal static class SigningInSetup
{
    /// <summary>In bytes. A login and passwords, sent also by people who are not signed in.</summary>
    private const int Body = 4096;

    extension(WebApplicationBuilder builder)
    {
        public void AddSigningIn()
        {
            builder
                .Services.AddOptions<PasswordOptions>()
                .Bind(builder.Configuration)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            builder.Services.AddSingleton<Passwords>();
            builder.Services.AddSingleton<SignInLimit>();
            builder.Services.AddSingleton<SignInStore>();
        }
    }

    extension(IEndpointRouteBuilder routes)
    {
        public void MapSigningIn()
        {
            // Closed as a whole, so an endpoint that says nothing is not open to everybody.
            var auth = routes.MapGroup("/api/auth").WithTags("Auth").RequireAuthorization();
            auth.WithMetadata(new RequestSizeLimitAttribute(Body));
            SignIn.Map(auth);
            SignOut.Map(auth);
            ShowMe.Map(auth);
            ChangePassword.Map(auth);
        }
    }
}
