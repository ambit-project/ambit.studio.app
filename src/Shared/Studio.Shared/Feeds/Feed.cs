namespace Studio.Shared.Feeds;

/// <summary>Something that another service gives and this one copies. Each part is one statement, so a new copy needs no class.</summary>
/// <param name="Name">For the log and the health check, e.g. <c>clients</c>.</param>
/// <param name="Take">Marks at most <c>@Portion</c> rows as taken and returns them, always in the same order.</param>
/// <param name="Waiting">For how many seconds the oldest row has been waiting.</param>
/// <param name="Apply">Writes one row. Its parameters are the columns of <paramref name="Take"/>. The same row again changes nothing.</param>
public sealed record Feed(string Name, string Take, string Waiting, string Apply);
