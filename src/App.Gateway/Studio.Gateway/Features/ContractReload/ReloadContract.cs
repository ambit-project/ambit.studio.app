using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Gateway.Features.ApiKeys;

namespace Studio.Gateway.Features.ContractReload;

/// <summary>For a pipeline, after a migration. Not in the description of the API, because the front end has no use for it.</summary>
internal static partial class ReloadContract
{
    public static void Map(IEndpointRouteBuilder routes) =>
        routes
            .MapPost("/api/admin/contract-reload", HandleAsync)
            .RequireApiKey("contract.reload")
            .ExcludeFromDescription();

    private static async Task<
        Results<Ok<IReadOnlyList<ReloadResult>>, JsonHttpResult<IReadOnlyList<ReloadResult>>, ProblemHttpResult>
    > HandleAsync(HttpContext context, ContractReloader reloader, ILogger<ContractReloader> logger)
    {
        var key = context.Features.GetRequiredFeature<UsedApiKey>();
        if (await reloader.TryReloadAsync() is not { } results)
        {
            LogBusy(logger, key.Name, key.Id);
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "Another reload is running. Try again when it ends."
            );
        }
        LogReloaded(logger, key.Name, key.Id, string.Join(", ", results.Select(Describe)));
        return results.All(result => result.Succeeded)
            ? TypedResults.Ok(results)
            : TypedResults.Json(results, statusCode: StatusCodes.Status502BadGateway);
    }

    private static string Describe(ReloadResult result) => $"{result.Name} {result.Fingerprint ?? "failed"}";

    [LoggerMessage(LogLevel.Information, "The key {Name} ({Id}) asked for the contracts to be loaded again: {Results}")]
    private static partial void LogReloaded(ILogger logger, string name, Guid id, string results);

    [LoggerMessage(LogLevel.Information, "The key {Name} ({Id}) asked for a reload while another one was running")]
    private static partial void LogBusy(ILogger logger, string name, Guid id);
}
