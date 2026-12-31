using App.SqlContract.Endpoints;
using App.SqlContract.Loading;
using App.SqlContract.OpenApi;
using App.SqlContract.Problems;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace App.SqlContract;

public static class SqlContractSetup
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Needs an <c>NpgsqlDataSource</c> in the container. The contract is loaded before the first request, and a wrong
        /// one stops the start.
        /// </summary>
        public void AddSqlContract(Action<SqlContractOptions> configure)
        {
            services.Configure(configure);
            services.AddSingleton<ContractRegistry>();
            services.AddSingleton<ContractRunner>();
            services.AddHostedService<ContractLoader>();
            services.AddHealthChecks().AddCheck<ContractCheck>("sql-contract");
            services.AddDatabaseProblems();
        }

        /// <summary>
        /// Answers for errors of the database, also for commands written by hand. Works with <c>UseExceptionHandler</c>.
        /// </summary>
        public void AddDatabaseProblems()
        {
            services.AddProblemDetails();
            services.AddExceptionHandler<DatabaseProblems>();
        }
    }

    extension(IServiceProvider services)
    {
        /// <summary>
        /// Reads the catalog again, for a host that has its own way of asking for it. When the new contract is wrong, throws
        /// <see cref="InvalidContractException"/> and the old one stays.
        /// </summary>
        public async Task<SqlContractState> ReloadSqlContractAsync(CancellationToken cancellationToken)
        {
            var contract = await services.GetRequiredService<ContractRegistry>().ReloadAsync(cancellationToken);
            return new SqlContractState(contract.Objects.Count, contract.Fingerprint);
        }
    }

    extension(IEndpointRouteBuilder routes)
    {
        /// <summary>
        /// The API of all modules. Asks for a signed-in person. What the host adds here, such as a permission, also concerns
        /// endpoints that appear after a reload.
        /// </summary>
        public IEndpointConventionBuilder MapSqlContract() => routes.MapModules(null);

        /// <summary>
        /// The API of one module, for a host where each of them needs something else, such as its own permission. A module
        /// that is not mapped has no addresses.
        /// </summary>
        public IEndpointConventionBuilder MapSqlContract(string module) =>
            routes.MapModules(routes.FindModule(module).Name);

        /// <summary>The OpenAPI document, from which a client is generated.</summary>
        public IEndpointConventionBuilder MapSqlContractDescription(string pattern) =>
            routes
                .MapGet(pattern, (ContractRegistry registry) =>
                    TypedResults.Text(registry.Current.Description, "application/json")
                )
                .ExcludeFromDescription();

        /// <summary>The same document with only one module, so that each can have a client of its own.</summary>
        public IEndpointConventionBuilder MapSqlContractDescription(string pattern, string module)
        {
            var found = routes.FindModule(module);
            return routes
                .MapGet(pattern, (ContractRegistry registry, IOptions<SqlContractOptions> options) =>
                    TypedResults.Text(
                        ContractDescription.Write(
                            [.. registry.Current.Objects.Where(one => one.Module.Name == module)],
                            options.Value,
                            found.Title
                        ),
                        "application/json"
                    )
                )
                .ExcludeFromDescription();
        }

        /// <summary>
        /// Reads the catalog again after a change in the database, without a restart. Keep it away from strangers. When the new
        /// contract is wrong, the old one stays.
        /// </summary>
        public IEndpointConventionBuilder MapSqlContractReload(string pattern) =>
            routes.MapPost(pattern, ReloadAsync).ExcludeFromDescription();

        private ContractConventions MapModules(string? module)
        {
            var endpoints = new ContractEndpoints(
                routes.ServiceProvider.GetRequiredService<ContractRegistry>(),
                routes.ServiceProvider.GetRequiredService<ContractRunner>(),
                routes.ServiceProvider.GetRequiredService<IOptions<SqlContractOptions>>(),
                module
            );
            routes.DataSources.Add(endpoints);
            return endpoints.Conventions;
        }

        private SqlContractModule FindModule(string name) =>
            routes
                .ServiceProvider.GetRequiredService<IOptions<SqlContractOptions>>()
                .Value.Modules.FirstOrDefault(module => module.Name == name)
            ?? throw new InvalidOperationException($"There is no module {name}.");
    }

    private static async Task<IResult> ReloadAsync(HttpContext context, CancellationToken cancellationToken)
    {
        try
        {
            return TypedResults.Ok(await context.RequestServices.ReloadSqlContractAsync(cancellationToken));
        }
        catch (InvalidContractException error)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status500InternalServerError, detail: error.Message);
        }
    }
}
