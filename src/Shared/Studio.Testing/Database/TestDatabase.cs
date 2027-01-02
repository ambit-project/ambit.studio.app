using System.Reflection;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Images;
using DotNet.Testcontainers.Networks;
using Npgsql;
using Studio.Testing.Queries;
using Testcontainers.PostgreSql;

namespace Studio.Testing.Database;

/// <summary>
/// One PostgreSQL for all tests of a project, with the roles from the same script and the objects from the same changelog as
/// everywhere else.
/// </summary>
public class TestDatabase : IAsyncLifetime
{
    /// <summary>Of every role that can sign in.</summary>
    public const string Password = "test";

    public const string Name = "studio";

    private const string Alias = "postgres";

    private readonly INetwork _network;
    private readonly PostgreSqlContainer _postgres;
    private readonly IFutureDockerImage _liquibase;

    public TestDatabase()
        : this(RepositoryFiles.Root, "") { }

    /// <summary>From another folder with the same layout. The tag keeps its image apart.</summary>
    protected TestDatabase(string root, string tag)
    {
        _network = new NetworkBuilder().Build();
        _postgres = new PostgreSqlBuilder("postgres:18.7")
            .WithNetwork(_network)
            .WithNetworkAliases(Alias)
            .WithUsername("postgres")
            .WithPassword(Password)
            .WithResourceMapping(FilePath.Of($"{root}/infrastructure/postgres/roles.sh"), DirectoryPath.Of("/"))
            .Build();
        _liquibase = new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory($"{root}/db")
            // Projects with tests start together, so each has its own name.
            .WithName($"studio-liquibase:{Assembly.GetEntryAssembly()!.GetName().Name!.ToLowerInvariant()}{tag}")
            .WithCleanUp(false)
            .Build();
    }

    public string Host => _postgres.Hostname;
    public int Port => _postgres.GetMappedPublicPort(5432);

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_liquibase.CreateAsync(), _postgres.StartAsync());
        await CreateRolesAsync();
        await MigrateAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await _network.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    /// <summary>As one of the roles, or as the superuser <c>postgres</c>.</summary>
    public async Task<NpgsqlConnection> OpenAsync(string role, string database = Name)
    {
        var settings = new NpgsqlConnectionStringBuilder
        {
            Host = Host,
            Port = Port,
            Database = database,
            Username = role,
            Password = Password,
            Pooling = false,
        };
        var connection = new NpgsqlConnection(settings.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        return connection;
    }

    /// <summary>Until it waits for a lock of another one. The database says so, and the test does not guess the time.</summary>
    public async Task WaitUntilBlockedAsync(NpgsqlConnection connection)
    {
        await using var admin = await OpenAsync("postgres");
        while (
            await admin.OneAsync<int>("select cardinality(pg_blocking_pids(@pid))", new { pid = connection.ProcessID })
            == 0
        )
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>The same script as in the compose file. Safe to run again.</summary>
    public async Task CreateRolesAsync()
    {
        var result = await _postgres.ExecAsync([
            "env",
            "PGHOST=127.0.0.1",
            "PGUSER=postgres",
            $"PGPASSWORD={Password}",
            $"DB_NAME={Name}",
            $"DB_MIGRATOR_PASSWORD={Password}",
            $"DB_APP_PASSWORD={Password}",
            "bash",
            "/roles.sh",
        ]);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"Creating roles failed: {result.Stderr}");
        }
    }

    /// <summary>
    /// A backup of one database restored into a new one, as Portabase does it: as the role of the migrations, without owners and
    /// rights, and with the schema public made again.
    /// </summary>
    public async Task RestoreCopyAsync(string from, string to)
    {
        const string server = "-h 127.0.0.1 -U app_migrator";
        var result = await _postgres.ExecAsync([
            "env",
            $"PGPASSWORD={Password}",
            "bash",
            "-ec",
            $"""
            pg_dump {server} -Fc -f /tmp/{to} {from}
            # Closed until nobody else may enter, because another test asks which databases are open to the services.
            psql -h 127.0.0.1 -U postgres -v ON_ERROR_STOP=1 -q \
                -c 'create database {to} owner app_migrator template template0 allow_connections false' \
                -c 'revoke all on database {to} from public' -c 'alter database {to} allow_connections true'
            psql {server} -d {to} -v ON_ERROR_STOP=1 -q -c 'drop schema public cascade'
            # Portabase makes it only when the backup does not have it.
            pg_restore -l /tmp/{to} | grep -q ' SCHEMA - public ' ||
                psql {server} -d {to} -v ON_ERROR_STOP=1 -q -c 'create schema public authorization app_migrator'
            pg_restore {server} -d {to} --no-owner --no-privileges --exit-on-error /tmp/{to}
            """,
        ]);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"Restoring a backup failed: {result.Stderr}");
        }
    }

    /// <summary>Runs Liquibase as in the compose file. Safe to run again.</summary>
    public async Task MigrateAsync(string database = Name)
    {
        await using var container = new ContainerBuilder(_liquibase)
            .WithNetwork(_network)
            .WithCommand(
                $"--url=jdbc:postgresql://{Alias}:5432/{database}",
                "--username=app_migrator",
                $"--password={Password}",
                "--changelog-file=changelog.yaml",
                "update"
            )
            .Build();
        await container.StartAsync();
        var exitCode = await container.GetExitCodeAsync();
        if (exitCode != 0)
        {
            var (output, errors) = await container.GetLogsAsync();
            throw new InvalidOperationException($"Migrations failed with {exitCode}: {output}{errors}");
        }
    }
}
