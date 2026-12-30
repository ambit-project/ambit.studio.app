namespace Studio.Jobs.Worker.Tasks;

/// <summary>
/// The attempt failed for a known reason. Both texts are kept and shown, so they are always our own words: a message from another
/// system could quote a document or an address.
/// </summary>
/// <param name="code">E.g. <c>pdf_refused</c>.</param>
/// <param name="description">One sentence for an administrator.</param>
public sealed class TaskFailedException(string code, string description, Exception? inner = null)
    : Exception(description, inner)
{
    public string Code { get; } = code;
}
