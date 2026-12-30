namespace Studio.Jobs.Worker.Tasks;

/// <param name="RunId">This attempt.</param>
/// <param name="Kind">The code from <c>jobs.task_kinds</c>.</param>
/// <param name="SubjectId">What the task is about, e.g. an offer.</param>
/// <param name="ActorId">Who ordered it.</param>
public sealed record StartedTask(Guid RunId, string Kind, Guid SubjectId, Guid ActorId);
