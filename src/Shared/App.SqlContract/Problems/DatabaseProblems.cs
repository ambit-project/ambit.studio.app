using App.SqlContract.Catalog;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace App.SqlContract.Problems;

/// <summary>
/// Turns a refusal of the database into an answer. A procedure refuses with a code U1xxx: the third character says which
/// status it is, the text is for the person, and the column says which field of the form it is about.
/// </summary>
internal sealed partial class DatabaseProblems(IProblemDetailsService problems, ILogger<DatabaseProblems> logger)
    : IExceptionHandler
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

    private ProblemDetails? Describe(Exception exception) =>
        exception switch
        {
            InvalidRequestException invalid => Problem(
                StatusCodes.Status400BadRequest,
                invalid.Message,
                invalid.FieldName
            ),
            PostgresException { SqlState: ['U', '1', _, _, _] code } refusal => Problem(
                StatusOf(code),
                refusal.MessageText,
                refusal.ColumnName is { } column ? Naming.Camel(column) : null,
                code
            ),
            PostgresException { SqlState: PostgresErrorCodes.ReadOnlySqlTransaction } => Problem(
                StatusCodes.Status403Forbidden,
                "You can only read here. Nothing was changed."
            ),
            // PostgreSQL has no text with the character zero in it.
            PostgresException { SqlState: PostgresErrorCodes.CharacterNotInRepertoire } => Problem(
                StatusCodes.Status400BadRequest,
                "The text has a character that cannot be saved."
            ),
            PostgresException broken when RuleOfTable(broken) is var (status, detail) => Broken(broken, status, detail),
            _ when DatabaseUnavailable.IsCauseOf(exception) => Problem(
                StatusCodes.Status503ServiceUnavailable,
                "The service is busy. Try again in a moment."
            ),
            _ => null,
        };

    private static int StatusOf(string code) =>
        code[2] switch
        {
            '3' => StatusCodes.Status403Forbidden,
            '4' => StatusCodes.Status404NotFound,
            '9' => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };

    /// <summary>What the table refused, because the procedure had not checked it.</summary>
    private static (int Status, string Detail)? RuleOfTable(PostgresException broken) =>
        broken.SqlState switch
        {
            // Two people did the same at the same moment, and only the index noticed.
            PostgresErrorCodes.UniqueViolation => (StatusCodes.Status409Conflict, "This already exists."),
            PostgresErrorCodes.ExclusionViolation => (
                StatusCodes.Status409Conflict,
                "This overlaps with something that already exists."
            ),
            PostgresErrorCodes.ForeignKeyViolation => (
                StatusCodes.Status409Conflict,
                "Something that this refers to does not exist, or this is still used."
            ),
            PostgresErrorCodes.NotNullViolation => (StatusCodes.Status400BadRequest, "A required value is missing."),
            PostgresErrorCodes.CheckViolation
            or PostgresErrorCodes.StringDataRightTruncation
            or PostgresErrorCodes.NumericValueOutOfRange
            or PostgresErrorCodes.InvalidTextRepresentation
            or PostgresErrorCodes.InvalidDatetimeFormat
            or PostgresErrorCodes.DatetimeFieldOverflow => (
                StatusCodes.Status400BadRequest,
                "One of the values is not allowed."
            ),
            _ => null,
        };

    /// <summary>The names of the rule stay in the log, where somebody can add the missing check.</summary>
    private ProblemDetails Broken(PostgresException broken, int status, string detail)
    {
        LogBroken(broken.SqlState, broken.ConstraintName ?? broken.ColumnName, broken.Where);
        return Problem(status, detail, code: broken.SqlState);
    }

    private static ProblemDetails Problem(int status, string detail, string? field = null, string? code = null)
    {
        var problem = new ProblemDetails { Status = status, Detail = detail };
        if (code is not null)
        {
            problem.Extensions["dbError"] = code;
        }
        if (field is not null)
        {
            problem.Extensions["errors"] = new Dictionary<string, string[]> { [field] = [detail] };
        }
        return problem;
    }

    [LoggerMessage(LogLevel.Warning, "Only the table refused, with {State}: {Rule}, in {Where}")]
    private partial void LogBroken(string state, string? rule, string? where);
}
