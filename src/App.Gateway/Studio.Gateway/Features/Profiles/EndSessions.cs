using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Gateway.Sessions;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.Profiles;

/// <summary>For a computer that was left signed in, or an address that nobody recognizes.</summary>
internal static class EndSessions
{
    public static void Map(IEndpointRouteBuilder profiles)
    {
        profiles
            .MapDelete("/{id:guid}/sessions/{sessionId:guid}", EndOneAsync)
            .WithName("endSession")
            .WithSummary("Sign out in one place")
            .WithDescription("A session that has already ended is a success.");
        profiles
            .MapDelete("/{id:guid}/sessions", EndOthersAsync)
            .WithName("endOtherSessions")
            .WithSummary("Sign out everywhere else")
            .WithDescription("The session that asks stays.");
    }

    private static Task<NoContent> EndOneAsync(
        Guid id,
        Guid sessionId,
        HttpRequest request,
        CurrentUser user,
        ProfileStore store,
        CancellationToken cancellationToken
    ) => EndAsync(id, sessionId, request, user, store, cancellationToken);

    private static Task<NoContent> EndOthersAsync(
        Guid id,
        HttpRequest request,
        CurrentUser user,
        ProfileStore store,
        CancellationToken cancellationToken
    ) => EndAsync(id, null, request, user, store, cancellationToken);

    private static async Task<NoContent> EndAsync(
        Guid id,
        Guid? session,
        HttpRequest request,
        CurrentUser user,
        ProfileStore store,
        CancellationToken cancellationToken
    )
    {
        await store.EndSessionsAsync(user.Id, id, session, SessionCookie.ReadTokenHash(request)!, cancellationToken);
        return TypedResults.NoContent();
    }
}
