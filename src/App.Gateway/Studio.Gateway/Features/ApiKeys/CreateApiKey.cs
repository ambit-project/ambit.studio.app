using System.ComponentModel;
using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Gateway.Sessions;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.ApiKeys;

internal static class CreateApiKey
{
    private sealed record CreateApiKeyRequest(string Name, [property: Description("30, 90 or 365")] int Days);

    public static void Map(IEndpointRouteBuilder keys) =>
        keys.MapPost("", HandleAsync)
            .WithName("createApiKey")
            .WithSummary("Create a key")
            .WithDescription("Returns the key, which cannot be read again.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Ok<NewApiKeyResponse>> HandleAsync(
        CreateApiKeyRequest request,
        CurrentUser user,
        ApiKeyStore store,
        CancellationToken cancellationToken
    )
    {
        var key = ApiKey.Shape.New();
        var id = await store.CreateAsync(
            user.Id,
            request.Name,
            request.Days,
            SessionToken.Hash(key),
            ApiKey.Shape.BeginningOf(key),
            cancellationToken
        );
        return TypedResults.Ok(new NewApiKeyResponse(id, key));
    }
}
