namespace Studio.Delivery.Api.Clients;

internal static class ClientCopySetup
{
    extension(WebApplicationBuilder builder)
    {
        public void AddClientCopy()
        {
            builder.Services.AddSingleton<ClientFeed>();
            builder.Services.AddHostedService<ClientCopy>();
            builder.Services.AddHealthChecks().AddCheck<ClientCopyCheck>("client-copy");
        }
    }
}
