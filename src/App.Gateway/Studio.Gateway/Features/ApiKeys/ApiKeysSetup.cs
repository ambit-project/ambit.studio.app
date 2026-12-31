using Studio.Gateway.Sessions;
using Studio.Shared.Sessions;

namespace Studio.Gateway.Features.ApiKeys;

internal static class ApiKeysSetup
{
    extension(WebApplicationBuilder builder)
    {
        public void AddApiKeys()
        {
            builder.Services.AddSingleton<ApiKeyStore>();
            builder.Services.AddSingleton<ApiKeyLimit>();
        }
    }

    extension(IEndpointRouteBuilder routes)
    {
        /// <summary>For a person, with an ordinary session. A key does not open these.</summary>
        public void MapApiKeys()
        {
            var keys = routes.MapGroup("/api/api-keys").WithTags("ApiKeys").RequirePermission("api_keys.manage");
            ListApiKeys.Map(keys);
            CreateApiKey.Map(keys);
            RevokeApiKey.Map(keys);
        }
    }

    extension(RouteHandlerBuilder endpoint)
    {
        /// <summary>For a program. The handler finds the key in the features of the request.</summary>
        public RouteHandlerBuilder RequireApiKey(string permission) =>
            endpoint
                .AllowAnonymous()
                .WithMetadata(new TakesNoCookie())
                .AddEndpointFilterFactory(
                    (factory, next) =>
                    {
                        var services = factory.ApplicationServices;
                        var filter = new ApiKeyFilter(
                            services.GetRequiredService<ApiKeyStore>(),
                            services.GetRequiredService<ApiKeyLimit>(),
                            permission
                        );
                        return invocation => filter.InvokeAsync(invocation, next);
                    }
                );
    }
}
