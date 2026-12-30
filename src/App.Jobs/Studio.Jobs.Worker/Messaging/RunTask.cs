namespace Studio.Jobs.Worker.Messaging;

/// <summary>The only message. What there is to do is in the database.</summary>
/// <param name="TaskId">From <c>jobs.tasks</c>.</param>
/// <param name="Attempt">How many attempts there were before. An old message has another number than the task, and starts nothing.</param>
public sealed record RunTask(Guid TaskId, int Attempt)
{
    /// <summary>Why it was not sent. Stays in this process.</summary>
    internal Exception? SendingError { get; set; }
}
