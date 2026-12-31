using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Protocol;
using Studio.Mcp.Services;

namespace Studio.Mcp.Tools;

/// <summary>Passes a call on to the service, and its answer back. A refusal of the database comes back as a sentence.</summary>
internal sealed partial class ToolCaller(ServiceClient services, ILogger<ToolCaller> logger)
{
    public async Task<CallToolResult> CallAsync(
        ServiceTool tool,
        IEnumerable<KeyValuePair<string, JsonElement>> arguments,
        CancellationToken cancellationToken
    )
    {
        ServiceAnswer answer;
        try
        {
            answer = tool.IsReading
                ? await services.ReadAsync(tool.Module.Address, tool.Path, ToQuery(tool, arguments), cancellationToken)
                : await services.ChangeAsync(tool.Module.Address, tool.Path, ToBody(arguments), cancellationToken);
        }
        // It did not answer at all, or not in time.
        catch (Exception error)
            when (error is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            LogNoAnswer(error, tool.Tool.Name);
            return Failed(
                tool.IsReading
                    ? "The service does not answer. Try again in a moment."
                    : "The service did not answer, so it is not known whether this was saved. Read it before you try again."
            );
        }
        LogCalled(tool.Tool.Name, answer.Status);
        return answer switch
        {
            { IsSuccess: false } => Failed(Problem.ToSentence(answer)),
            { Text: "" } => Succeeded("Done."),
            _ => Succeeded(tool.IsReading ? Rows.Cut(answer.Text) : answer.Text),
        };
    }

    public static CallToolResult Succeeded(string text) => new() { Content = [new TextContentBlock { Text = text }] };

    private static CallToolResult Failed(string text) =>
        new() { IsError = true, Content = [new TextContentBlock { Text = text }] };

    /// <summary>An empty value means the same as none.</summary>
    private static QueryString ToQuery(ServiceTool tool, IEnumerable<KeyValuePair<string, JsonElement>> arguments)
    {
        var values = arguments
            .Where(argument => argument.Value.ValueKind != JsonValueKind.Null)
            .ToDictionary(argument => argument.Key, string? (argument) => argument.Value.ToString());
        if (tool.Tool.InputSchema.GetProperty("properties").TryGetProperty(Rows.Parameter, out _))
        {
            values[Rows.Parameter] = Rows.Limited(values.GetValueOrDefault(Rows.Parameter));
        }
        return QueryString.Create(values);
    }

    private static JsonObject ToBody(IEnumerable<KeyValuePair<string, JsonElement>> arguments) =>
        new(
            arguments.Select(argument =>
                KeyValuePair.Create(argument.Key, JsonSerializer.SerializeToNode(argument.Value))
            )
        );

    // Without the arguments, which may have the data of clients.
    [LoggerMessage(LogLevel.Information, "An agent used {Tool}, with the answer {Status}")]
    private partial void LogCalled(string tool, int status);

    [LoggerMessage(LogLevel.Warning, "The service did not answer to {Tool}")]
    private partial void LogNoAnswer(Exception error, string tool);
}
