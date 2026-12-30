using App.SqlContract.Endpoints;
using App.SqlContract.Loading;
using App.SqlContract.Problems;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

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
            services.AddSingleton<ContractEndpoints>();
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

    extension(IEndpointRouteBuilder routes)
    {
        /// <summary>
        /// The API of all modules. Asks for a signed-in person. What the host adds here, such as a permission, also concerns
        /// endpoints that appear after a reload.
        /// </summary>
        public IEndpointConventionBuilder MapSqlContract()
        {
            var endpoints = routes.ServiceProvider.GetRequiredService<ContractEndpoints>();
            routes.DataSources.Add(endpoints);
            return endpoints.Conventions;
        }

        /// <summary>The OpenAPI document, from which a client is generated.</summary>
        public IEndpointConventionBuilder MapSqlContractDescription(string pattern) =>
            routes
                .MapGet(pattern, (ContractRegistry registry) =>
                    TypedResults.Text(registry.Current.Description, "application/json")
                )
                .ExcludeFromDescription();

        /// <summary>
        /// Reads the catalog again after a change in the database, without a restart. Keep it away from strangers. When the new
        /// contract is wrong, the old one stays.
        /// </summary>
        public IEndpointConventionBuilder MapSqlContractReload(string pattern) =>
            routes.MapPost(pattern, ReloadAsync).ExcludeFromDescription();
    }

    private static async Task<IResult> ReloadAsync(ContractRegistry registry, CancellationToken cancellationToken)
    {
        try
        {
            var contract = await registry.ReloadAsync(cancellationToken);
            return TypedResults.Ok(new { contract.Objects.Count, contract.Fingerprint });
        }
        catch (InvalidContractException error)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status500InternalServerError, detail: error.Message);
        }
    }
}
