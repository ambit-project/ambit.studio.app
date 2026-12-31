using Studio.Gateway.Features.PersonalKeys;

namespace Studio.Gateway.Features.Agents;

internal static class AgentsSetup
{
    extension(WebApplicationBuilder builder)
    {
        public void AddAgents()
        {
            builder.Services.AddSingleton<PersonalKeyStore>();
            builder.Services.AddSingleton<PersonalKeyLimit>();
            builder.Services.AddSingleton<AgentForwarder>();
        }
    }

    extension(IEndpointRouteBuilder routes)
    {
        public void MapAgents() => AgentAddress.Map(routes);
    }
}
