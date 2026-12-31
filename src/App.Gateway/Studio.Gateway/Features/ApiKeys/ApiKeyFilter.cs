using Studio.Gateway.Limits;

namespace Studio.Gateway.Features.ApiKeys;

/// <summary>Of wrong keys.</summary>
internal sealed class ApiKeyLimit : FailureLimit;

/// <summary>
/// Lets in only a program with a key that may do this. The session of a person does not matter here, not even of an
/// administrator. Every wrong key gets the same answer.
/// </summary>
internal sealed class ApiKeyFilter(ApiKeyStore store, ApiKeyLimit limit, string permission) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext invocation, EndpointFilterDelegate next)
    {
        var context = invocation.HttpContext;
        // First, so a refused attempt does not reach the database.
        if (limit.Refuse(context) is { } tooMany)
        {
            return tooMany;
        }
        if (
            ApiKey.ReadHash(context.Request) is not { } hash
            || await store.UseAsync(hash, permission, context.RequestAborted) is not { } key
        )
        {
            limit.Failed(context);
            return TypedResults.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                detail: $"Send a key that works in the header {ApiKey.Header}."
            );
        }
        context.Features.Set(key);
        return await next(invocation);
    }
}
