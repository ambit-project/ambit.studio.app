using Microsoft.AspNetCore.Mvc;
using Studio.Gateway.Features.PersonalKeys;

namespace Studio.Gateway.Features.Profiles;

internal static class ProfilesSetup
{
    /// <summary>In bytes. The largest picture in Base64, and the JSON around it.</summary>
    private const int Body = 140 * 1024;

    extension(WebApplicationBuilder builder)
    {
        public void AddProfiles()
        {
            builder.Services.AddSingleton<ProfileStore>();
            builder.Services.AddSingleton<AvatarFiles>();
        }
    }

    extension(IEndpointRouteBuilder routes)
    {
        public void MapProfiles()
        {
            var profiles = routes
                .MapGroup("/api/profiles")
                .WithTags("Profiles")
                .RequireAuthorization()
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .WithMetadata(new RequestSizeLimitAttribute(Body));
            ShowProfile.Map(profiles);
            ChangeAvatar.Map(profiles);
            RemoveAvatar.Map(profiles);
            EndSessions.Map(profiles);
            CreatePersonalKey.Map(profiles);
            RevokePersonalKey.Map(profiles);
            ReadAvatar.Map(routes);
        }
    }
}
