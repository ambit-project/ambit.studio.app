using App.Files;
using Studio.Jobs.Worker.Tasks;

namespace Studio.Jobs.Worker.Offers;

/// <summary>Deletes a file that no row points at any more. Its key is what the task is about.</summary>
internal sealed class DeleteFile(string kind, Func<Guid, string> pathOf, IServiceProvider services) : ITaskHandler
{
    private readonly FileStore _files = services.GetRequiredService<FileStore>();

    public string Kind => kind;

    public async Task<SaveResult> RunAsync(StartedTask task, CancellationToken cancellationToken)
    {
        await _files.DeleteAsync(pathOf(task.SubjectId), cancellationToken);
        return (_, _) => Task.CompletedTask;
    }
}
