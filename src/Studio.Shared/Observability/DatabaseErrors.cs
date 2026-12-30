using System.Diagnostics;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Logs;

namespace Studio.Shared.Observability;

/// <summary>
/// An error of the database quotes the data that caused it, e.g. the tax number that is already taken. What leaves the
/// service says only which rule was broken and where.
/// </summary>
internal static class DatabaseErrors
{
    private const string Type = "exception.type";
    private const string Message = "exception.message";
    private const string StackTrace = "exception.stacktrace";

    /// <summary>Tags given here take the place of those that would be made from the whole error.</summary>
    private static readonly ActivityListener Traces = new()
    {
        ShouldListenTo = from => from.Name == TelemetrySetup.Database,
        ExceptionRecorder = (_, exception, ref tags) =>
        {
            if (Find(exception) is { } error)
            {
                foreach (var (name, value) in Describe(error))
                {
                    tags.Add(name, value);
                }
            }
        },
    };

    /// <summary>Adding it again changes nothing.</summary>
    public static void HideInTraces() => ActivitySource.AddActivityListener(Traces);

    private static PostgresException? Find(Exception? exception) =>
        exception as PostgresException ?? (exception is null ? null : Find(exception.InnerException));

    private static IEnumerable<KeyValuePair<string, object?>> Describe(PostgresException error) =>
        [
            new(Type, typeof(PostgresException).FullName),
            new(Message, $"{error.SqlState}: {error.MessageText}"),
            new(StackTrace, error.StackTrace),
        ];

    internal sealed class ForLogs : BaseProcessor<LogRecord>
    {
        public override void OnEnd(LogRecord data)
        {
            if (Find(data.Exception) is { } error)
            {
                data.Exception = null;
                data.Attributes = [.. data.Attributes ?? [], .. Describe(error)];
            }
        }
    }
}
