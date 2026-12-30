namespace Studio.Jobs.Worker.Tasks;

/// <summary>
/// The attempt failed for a known reason. Both texts are kept and shown, so they are always our own words: a message from another
/// system could quote a document or an address.
/// </summary>
/// <param name="code">E.g. <c>pdf_refused</c>.</param>
/// <param name="description">One sentence for an administrator, and for whoever ordered it.</param>
/// <param name="isFinal">Another attempt would end in the same way, so there is none.</param>
public sealed class TaskFailedException(string code, string description, Exception? inner = null, bool isFinal = false)
    : Exception(description, inner)
{
    public string Code { get; } = code;

    public bool IsFinal { get; } = isFinal;
}
