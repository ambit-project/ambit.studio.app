using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using Studio.Shared.Database;

namespace Studio.Shared.Http;

/// <summary>
/// Turns a refusal of a procedure into an answer. The code says which status it is, the text is for the person, and the
/// column says which field of the form it is about.
/// </summary>
internal sealed class DatabaseRefusals(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        if (Describe(exception) is not { } problem)
        {
            return false;
        }
        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problems.TryWriteAsync(new() { HttpContext = httpContext, ProblemDetails = problem });
    }

    private static ProblemDetails? Describe(Exception exception) =>
        exception switch
        {
            PostgresException { SqlState: ['U', '1', _, _, _] code } refusal => Refusal(refusal, StatusOf(code)),
            // Two people did the same at the same moment, and only the index noticed.
            PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } => new()
            {
                Status = StatusCodes.Status409Conflict,
                Detail = "This already exists.",
            },
            // PostgreSQL has no text with the character zero in it.
            PostgresException { SqlState: PostgresErrorCodes.CharacterNotInRepertoire } => new()
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = "The text has a character that cannot be saved.",
            },
            _ when DatabaseUnavailable.IsCauseOf(exception) => new()
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Detail = "The service is busy. Try again in a moment.",
            },
            _ => null,
        };

    private static ProblemDetails Refusal(PostgresException refusal, int status)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Detail = refusal.MessageText,
            Extensions = { ["dbError"] = refusal.SqlState },
        };
        if (refusal.ColumnName is { } column)
        {
            problem.Extensions["errors"] = new Dictionary<string, string[]>
            {
                [JsonNamingPolicy.CamelCase.ConvertName(PascalCase(column))] = [refusal.MessageText],
            };
        }
        return problem;
    }

    private static string PascalCase(string column) =>
        string.Concat(column.Split('_').Select(word => char.ToUpperInvariant(word[0]) + word[1..]));

    private static int StatusOf(string code) =>
        code[2] switch
        {
            '3' => StatusCodes.Status403Forbidden,
            '4' => StatusCodes.Status404NotFound,
            '9' => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };
}
