using App.SqlContract.Catalog;
using App.SqlContract.Loading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace App.SqlContract.Endpoints;

/// <summary>
/// The addresses of the current contract. Routing asks for them again after each reload, so they appear and disappear in a
/// running service.
/// </summary>
/// <param name="module">Only this one, or all of them when there is no name.</param>
internal sealed class ContractEndpoints(
    ContractRegistry registry,
    ContractRunner runner,
    IOptions<SqlContractOptions> options,
    string? module
) : EndpointDataSource
{
    private (Contract? Contract, IReadOnlyList<Endpoint> Endpoints) _built = (null, []);

    public ContractConventions Conventions { get; } = new();

    public override IReadOnlyList<Endpoint> Endpoints
    {
        get
        {
            var (contract, built) = (registry.Current, _built);
            if (built.Contract != contract)
            {
                _built = built = (contract, [.. Build(contract)]);
            }
            return built.Endpoints;
        }
    }

    public override IChangeToken GetChangeToken() => registry.Change;

    private IEnumerable<Endpoint> Build(Contract contract)
    {
        foreach (var found in contract.Objects.Where(found => IsServed(found.Module)))
        {
            switch (found.Kind)
            {
                case ContractKind.View:
                    var list = new ListEndpoint(found, options.Value);
                    yield return Create(found, HttpMethods.Get, found.Path, "_list", list.Prepare);
                    if (found.Id is not null)
                    {
                        var row = new RowEndpoint(found);
                        yield return Create(found, HttpMethods.Get, $"{found.Path}/{{id}}", "_get", row.Prepare);
                    }
                    break;
                case ContractKind.Function:
                    var function = new FunctionEndpoint(found, options.Value);
                    yield return Create(found, HttpMethods.Get, found.Path, "", function.Prepare);
                    break;
                case ContractKind.Procedure:
                    yield return Create(HttpMethods.Post, found.Path, found.OperationId, Call(new(found)));
                    break;
            }
        }
        // An unknown address asks who it is too, so a stranger does not learn which addresses exist.
        foreach (var served in options.Value.Modules.Where(IsServed))
        {
            yield return Create(
                null,
                $"/api/{served.Name}/{{**unknown}}",
                null,
                contract.IsLoaded ? TypedResults.NotFound().ExecuteAsync : NotLoaded.ExecuteAsync
            );
        }
    }

    private bool IsServed(SqlContractModule one) => module is null || one.Name == module;

    private RequestDelegate Call(ProcedureEndpoint procedure) =>
        async context =>
            await runner.RunAsync(context, await procedure.PrepareAsync(context.Request, context.RequestAborted));

    private static IResult NotLoaded =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            detail: "The service is starting. Try again in a moment."
        );

    private Endpoint Create(
        ContractObject found,
        string method,
        string pattern,
        string suffix,
        Func<HttpRequest, ContractCall> prepare
    ) =>
        Create(method, pattern, found.OperationId + suffix, context =>
            runner.RunAsync(context, prepare(context.Request))
        );

    private Endpoint Create(string? method, string pattern, string? name, RequestDelegate handle)
    {
        var builder = new RouteEndpointBuilder(handle, RoutePatternFactory.Parse(pattern), order: 0)
        {
            DisplayName = $"{method} {pattern}".Trim(),
        };
        if (method is not null)
        {
            builder.Metadata.Add(new HttpMethodMetadata([method]));
        }
        if (name is not null)
        {
            builder.Metadata.Add(new EndpointNameMetadata(name));
        }
        // Closed, unless the host opens it on purpose.
        builder.Metadata.Add(new AuthorizeAttribute());
        Conventions.Apply(builder);
        return builder.Build();
    }
}

/// <summary>What the host wants for every endpoint, also for those that do not exist yet.</summary>
internal sealed class ContractConventions : IEndpointConventionBuilder
{
    private readonly List<Action<EndpointBuilder>> _conventions = [];

    public void Add(Action<EndpointBuilder> convention) => _conventions.Add(convention);

    public void Apply(EndpointBuilder endpoint)
    {
        foreach (var convention in _conventions)
        {
            convention(endpoint);
        }
    }
}
