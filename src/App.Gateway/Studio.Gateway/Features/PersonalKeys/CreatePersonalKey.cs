using System.ComponentModel;
using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Gateway.Sessions;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.PersonalKeys;

internal sealed record CreatePersonalKeyRequest(
    string Name,
    [property: Description("30, 90 or 365")] int Days,
    [property: Description("Then the database refuses every change")] bool ReadOnly
);

/// <summary>The only moment when the key can be read.</summary>
internal sealed record NewPersonalKeyResponse(Guid Id, string Key)
{
    // A record prints its fields, and a key must not get to a log.
    public override string ToString() => nameof(NewPersonalKeyResponse);
}

internal static class CreatePersonalKey
{
    public static void Map(IEndpointRouteBuilder profiles) =>
        profiles
            .MapPost("/own/keys", HandleAsync)
            .WithName("createPersonalKey")
            .WithSummary("Create a key for an agent")
            .WithDescription("The agent works on behalf of whoever asks. Returns the key, which cannot be read again.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Ok<NewPersonalKeyResponse>> HandleAsync(
        CreatePersonalKeyRequest request,
        CurrentUser user,
        PersonalKeyStore store,
        CancellationToken cancellationToken
    )
    {
        var key = PersonalKey.Shape.New();
        var id = await store.CreateAsync(
            user.Id,
            request,
            SessionToken.Hash(key),
            PersonalKey.Shape.BeginningOf(key),
            cancellationToken
        );
        return TypedResults.Ok(new NewPersonalKeyResponse(id, key));
    }
}
