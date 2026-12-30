using Studio.Gateway.Features.Accounts;

namespace Studio.Gateway.Features.SigningIn;

internal sealed class FirstAdministratorOptions
{
    [ConfigurationKeyName("ADMIN_LOGIN")]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public string Login { get; init; } = "";

    [ConfigurationKeyName("ADMIN_PASSWORD")]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global - filled from the configuration.
    public string Password { get; init; } = "";
}

/// <summary>Without it nobody could sign in to an empty system. Does nothing once anybody has an account.</summary>
internal static partial class FirstAdministrator
{
    extension(WebApplication app)
    {
        /// <summary>A wrong password in the settings stops the start: it is better than to start without anybody.</summary>
        public async Task CreateFirstAdministratorAsync()
        {
            var settings = app.Configuration.Get<FirstAdministratorOptions>() ?? new FirstAdministratorOptions();
            if (settings.Login == "")
            {
                return;
            }
            if (Passwords.Check(settings.Password) is { } wrong)
            {
                throw new InvalidOperationException($"Wrong ADMIN_PASSWORD. {wrong}");
            }
            var hash = app.Services.GetRequiredService<Passwords>().Hash(settings.Password);
            if (
                await app
                    .Services.GetRequiredService<AccountStore>()
                    .CreateFirstAsync(settings.Login, "Administrator", hash, CancellationToken.None)
            )
            {
                LogCreated(app.Logger);
            }
        }
    }

    [LoggerMessage(LogLevel.Information, "Created the first administrator, with the login from ADMIN_LOGIN")]
    private static partial void LogCreated(ILogger logger);
}
