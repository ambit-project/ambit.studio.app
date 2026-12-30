using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Studio.Shared.Sessions;

namespace Studio.Shared.Http;

public static class ServiceApi
{
    extension(IEndpointRouteBuilder routes)
    {
        /// <summary>
        /// The whole API of a service. The permission is asked for here once, so no endpoint can forget it. An unknown
        /// address asks for it too, so a stranger does not learn which addresses exist.
        /// </summary>
        public RouteGroupBuilder MapServiceApi(string prefix, string permission)
        {
            var api = routes.MapGroup(prefix).RequirePermission(permission);
            api.Map("{**unknown}", () => TypedResults.NotFound());
            return api;
        }
    }
}
