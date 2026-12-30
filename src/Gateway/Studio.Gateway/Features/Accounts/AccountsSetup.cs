using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Accounts;

internal static class AccountsSetup
{
    extension(WebApplicationBuilder builder)
    {
        public void AddAccounts()
        {
            builder.Services.AddSingleton<AccountStore>();
        }
    }

    extension(IEndpointRouteBuilder routes)
    {
        public void MapAccounts()
        {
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
