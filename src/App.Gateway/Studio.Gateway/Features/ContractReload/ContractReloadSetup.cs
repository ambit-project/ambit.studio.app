namespace Studio.Gateway.Features.ContractReload;

internal static class ContractReloadSetup
{
    extension(WebApplicationBuilder builder)
    {
        public void AddContractReload()
        {
            builder.Services.AddSingleton<ContractReloader>();
            builder
                .Services.AddHttpClient(ContractReloader.Client, client => client.Timeout = ContractReloader.Patience)
                // A service never sends anybody elsewhere, so an answer that does is wrong.
                .ConfigurePrimaryHttpMessageHandler(() =>
                    new SocketsHttpHandler
                    {
                        AllowAutoRedirect = false,
                        UseCookies = false,
                        UseProxy = false,
                    }
                );
        }
    }

    extension(IEndpointRouteBuilder routes)
    {
        public void MapContractReload() => ReloadContract.Map(routes);
    }
}
