using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Studio.Gateway.Features.PersonalKeys;
using Studio.Gateway.Limits;
using Studio.Gateway.Sessions;

namespace Studio.Gateway.Features.Agents;

/// <summary>Of wrong keys.</summary>
internal sealed class PersonalKeyLimit : FailureLimit;

/// <summary>
/// The only address where a key of a person works. The session of a browser does not work here, so a foreign page gains nothing
/// from the exception to the rule about our own pages.
/// </summary>
internal static class AgentAddress
{
    public const string Path = "/mcp";

    /// <summary>In bytes. The longest note has 4000 characters.</summary>
    private const int Body = 256 * 1024;

    public static void Map(IEndpointRouteBuilder routes)
    {
        routes
            .Map(Path, HandleAsync)
            .AllowAnonymous()
            .WithMetadata(new TakesNoCookie(), new RequestSizeLimitAttribute(Body))
            .ExcludeFromDescription();
        // Here a client looks for a way to sign in. There is none, and the page of the front end would only confuse it.
        routes.Map("/.well-known/{**unknown}", TypedResults.NotFound).AllowAnonymous().ExcludeFromDescription();
    }

    private static async Task<Results<EmptyHttpResult, StatusCodeHttpResult, ProblemHttpResult>> HandleAsync(
        HttpContext context,
        PersonalKeyStore keys,
        PersonalKeyLimit limit,
        AgentForwarder forwarder
    )
    {
        // Every request is complete in itself, so there is no stream to listen to and no session to end.
        if (!HttpMethods.IsPost(context.Request.Method))
        {
            context.Response.Headers.Allow = HttpMethods.Post;
            return TypedResults.StatusCode(StatusCodes.Status405MethodNotAllowed);
        }
        // First, so a refused attempt does not reach the database.
        if (limit.Refuse(context) is { } tooMany)
        {
            return tooMany;
        }
        // Not counted, because it guesses nothing and costs nothing.
        if (PersonalKey.ReadHash(context.Request) is not { } hash)
        {
            return Refused(context);
        }
        if (!await keys.UseAsync(hash, context.RequestAborted))
        {
            limit.Failed(context);
            return Refused(context);
        }
        await forwarder.SendAsync(context, hash);
        return TypedResults.Empty;
    }

    private static ProblemHttpResult Refused(HttpContext context)
    {
        context.Response.Headers.WWWAuthenticate = "Bearer";
        return TypedResults.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            detail: "Send a key from your profile that works, in the header Authorization: Bearer."
        );
    }
}
