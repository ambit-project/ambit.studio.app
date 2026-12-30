using System.Net.Sockets;
using Npgsql;

namespace App.SqlContract.Problems;

/// <summary>Recognizes database errors that do not come from any rule and may pass when repeated.</summary>
internal static class DatabaseUnavailable
{
    private static readonly HashSet<string> States =
    [
        PostgresErrorCodes.DeadlockDetected,
        PostgresErrorCodes.SerializationFailure,
        PostgresErrorCodes.LockNotAvailable,
        // The limit of time for one statement.
        PostgresErrorCodes.QueryCanceled,
        PostgresErrorCodes.TooManyConnections,
        PostgresErrorCodes.AdminShutdown,
        PostgresErrorCodes.CrashShutdown,
        PostgresErrorCodes.CannotConnectNow,
    ];

    public static bool IsCauseOf(Exception error)
    {
        for (var cause = error; cause is not null; cause = cause.InnerException)
        {
            switch (cause)
            {
                case PostgresException postgres:
                    // Class 08 is a lost or refused connection.
                    return postgres.SqlState.StartsWith("08", StringComparison.Ordinal)
                        || States.Contains(postgres.SqlState);
                // No free connection in time, or no connection at all.
                case NpgsqlException { InnerException: TimeoutException or SocketException or IOException }:
                    return true;
            }
        }
        return false;
    }
}
