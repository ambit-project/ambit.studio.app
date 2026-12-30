using System.ComponentModel;
using Microsoft.AspNetCore.Http.HttpResults;
using Studio.Gateway.Features.Profiles;
using Studio.Gateway.Http;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.SigningIn;

internal static class ShowMe
{
    private sealed record MeResponse(
        Guid Id,
        string Login,
        string Name,
        [property: Description("Until it changes, only this answer, the change of the password and signing out work")]
            bool MustChangePassword,
        [property: Description("What the person may do. Screens depend on these, not on roles")]
            IReadOnlyList<string> Permissions,
        [property: Description("Key of the picture, or null without one")] Guid? Avatar,
        [property: Description("Whether the page /scalar with the description of the API is turned on")] bool HasApiPage
    );

    public static void Map(IEndpointRouteBuilder auth) =>
        auth.MapGet("/me", HandleAsync).WithName("me").WithSummary("Get the signed-in person");

    private static async Task<Ok<MeResponse>> HandleAsync(
        CurrentUser user,
        ProfileStore profiles,
        IConfiguration configuration,
        IHostEnvironment environment,
        CancellationToken cancellationToken
    ) =>
        TypedResults.Ok(
            new MeResponse(
                user.Id,
                user.Login,
                user.Name,
                user.MustChangePassword,
                user.Permissions,
                await profiles.OwnAvatarAsync(user.Id, cancellationToken),
                ApiDescription.IsShown(configuration, environment)
            )
        );
}
