using Dapper;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Studio.Shared.Database;

public static class DatabaseSetup
{
    private const int SecondsToWait = 3;

    // Npgsql prepares nothing by itself.
    private const int PreparedStatements = 100;

    extension(WebApplicationBuilder builder)
    {
        /// <summary>
        /// The only connections of the service. The role is a part of the code and not a setting, because the rights of the
        /// service depend on it.
        /// </summary>
        public void AddDatabase(string role)
        {
            // password_hash fills PasswordHash.
            DefaultTypeMap.MatchNamesWithUnderscores = true;
            builder
                .Services.AddOptions<DatabaseOptions>()
                .Bind(builder.Configuration)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            builder.Services.AddSingleton(services =>
                CreatePool(role, services.GetRequiredService<IOptions<DatabaseOptions>>().Value)
            );
        }
    }

    private static NpgsqlDataSource CreatePool(string role, DatabaseOptions options)
    {
        var settings = new NpgsqlConnectionStringBuilder
        {
            Host = options.Host,
            Port = options.Port,
            Database = options.Name,
            Username = role,
            Password = options.Password,
            ApplicationName = role,
            MaxPoolSize = options.PoolSize,
            // Counts both waiting for a free connection and opening a new one.
            Timeout = SecondsToWait,
            MaxAutoPrepare = PreparedStatements,
            // Not used here, and the image has no library for it.
            GssEncryptionMode = GssEncryptionMode.Disable,
        };
        // With the name of the role in the metrics, and not with the whole connection string.
        return new NpgsqlDataSourceBuilder(settings.ConnectionString) { Name = role }.Build();
    }
}
