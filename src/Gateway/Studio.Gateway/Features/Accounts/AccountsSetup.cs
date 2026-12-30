using Microsoft.AspNetCore.Mvc;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Accounts;

internal static class AccountsSetup
{
    /// <summary>In bytes. A login and passwords, sent also by people who are not signed in.</summary>
    private const int AuthBody = 4096;

    extension(WebApplicationBuilder builder)
    {
        public void AddAccounts()
        {
            builder
                .Services.AddOptions<PasswordOptions>()
                .Bind(builder.Configuration)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            builder.Services.AddSingleton<Passwords>();
            builder.Services.AddSingleton<SignInLimit>();
            builder.Services.AddSingleton<SignInStore>();
            builder.Services.AddSingleton<AccountStore>();
        }
    }

    extension(IEndpointRouteBuilder routes)
    {
        public void MapAccounts()
        {
            // Closed as a whole, so an endpoint that says nothing is not open to everybody.
            var auth = routes.MapGroup("/api/auth").WithTags("Auth").RequireAuthorization();
            auth.WithMetadata(new RequestSizeLimitAttribute(AuthBody));
            SignIn.Map(auth);
            SignOut.Map(auth);
            ShowMe.Map(auth);
            ChangePassword.Map(auth);

            var accounts = routes.MapGroup("/api/accounts").WithTags("Accounts").RequirePermission("accounts.manage");
            ListAccounts.Map(accounts);
            CreateAccount.Map(accounts);
            ChangeAccount.Map(accounts);
            BlockAccount.Map(accounts);
            UnblockAccount.Map(accounts);
            GiveTemporaryPassword.Map(accounts);
        }
    }
}
