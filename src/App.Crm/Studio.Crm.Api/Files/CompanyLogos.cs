using App.Files;
using Dapper;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Net.Http.Headers;
using Npgsql;
using Studio.Shared.Database;
using Studio.Shared.Sessions;

namespace Studio.Crm.Api.Files;

/// <summary>Each logo has a new key, and the row in the database says which one is valid. An old file is deleted by the worker.</summary>
internal static class CompanyLogos
{
    private sealed record SetLogoRequest(byte[] Content);

    public static void Map(IEndpointRouteBuilder api)
    {
        api.MapGet("/company-logos/{key:guid}", ReadAsync);
        api.MapPut("/company-logos/{companyId:guid}", SetAsync);
    }

    /// <summary>For everybody in the CRM, because everybody there sees all companies.</summary>
    private static async Task<Results<FileContentHttpResult, NotFound>> ReadAsync(
        Guid key,
        HttpResponse response,
        FileStore files,
        CancellationToken cancellationToken
    )
    {
        if (await files.FindAsync(PathOf(key), cancellationToken) is not { } logo)
        {
            return TypedResults.NotFound();
        }
        // This one never changes. Only the browser of the person may keep it.
        response.Headers[HeaderNames.CacheControl] = "private, max-age=31536000, immutable";
        return TypedResults.File(logo.Content, logo.ContentType);
    }

    private static async Task<Results<NoContent, ValidationProblem>> SetAsync(
        Guid companyId,
        SetLogoRequest request,
        CurrentUser user,
        NpgsqlDataSource db,
        FileStore files,
        CancellationToken cancellationToken
    )
    {
        if (LogoPicture.Check(request.Content) is not { } logo)
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]> { ["content"] = [LogoPicture.Rule] },
                detail: LogoPicture.Rule
            );
        }
        // The file first, so that a row never points at nothing.
        var key = Guid.CreateVersion7();
        await files.SaveAsync(PathOf(key), logo, cancellationToken);
        try
        {
            await db.RunAsAsync(
                user.Id,
                connection =>
                    connection.ExecuteAsync(
                        new CommandDefinition(
                            "call crm_internal.company_logo_set(@companyId, @key)",
                            new { companyId, key },
                            cancellationToken: cancellationToken
                        )
                    ),
                cancellationToken
            );
        }
        catch (PostgresException)
        {
            // Refused, so no row points at it. After any other error nobody knows, and then the file stays.
            await files.DeleteAsync(PathOf(key), CancellationToken.None);
            throw;
        }
        return TypedResults.NoContent();
    }

    private static string PathOf(Guid key) => $"logos/{key}";
}
