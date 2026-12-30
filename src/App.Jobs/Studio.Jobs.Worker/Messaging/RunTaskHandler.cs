using Studio.Jobs.Worker.Tasks;

namespace Studio.Jobs.Worker.Messaging;

/// <summary>Called by Wolverine through the code in Internal/Generated.</summary>
public static class RunTaskHandler
{
    public static Task HandleAsync(RunTask message, TaskRunner runner, CancellationToken cancellationToken) =>
        runner.RunAsync(message, cancellationToken);
}
