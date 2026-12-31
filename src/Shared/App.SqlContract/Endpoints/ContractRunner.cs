using System.Buffers;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Npgsql;

namespace App.SqlContract.Endpoints;

/// <summary>
/// One request is one transaction, on behalf of the person who asks. The connection is taken only for the time of the command:
/// after the whole request has come, and before the answer is sent. A slow client does not hold it.
/// </summary>
internal sealed class ContractRunner(NpgsqlDataSource db, IOptions<SqlContractOptions> options)
{
    public async Task RunAsync(HttpContext context, ContractCall call)
    {
        var body = new ArrayBufferWriter<byte>();
        var status = await RunAsync(call, context, body, context.RequestAborted);
        if (status == StatusCodes.Status404NotFound)
        {
            await TypedResults.Problem(statusCode: status, detail: "This does not exist.").ExecuteAsync(context);
            return;
        }
        context.Response.StatusCode = status;
        if (body.WrittenCount > 0)
        {
            context.Response.ContentType = "application/json";
            context.Response.ContentLength = body.WrittenCount;
            await context.Response.BodyWriter.WriteAsync(body.WrittenMemory, context.RequestAborted);
        }
    }

    private async Task<int> RunAsync(
        ContractCall call,
        HttpContext context,
        IBufferWriter<byte> body,
        CancellationToken cancellationToken
    )
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        // Rolled back when disposed without a commit.
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await StartAsync(connection, call.IsReadOnly || options.Value.IsReadOnly(context), context, cancellationToken);

        await using var command = call.Command;
        command.Connection = connection;
        int status;
        await using (var json = new Utf8JsonWriter(body))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            status = await call.AnswerAsync(reader, json, cancellationToken);
        }
        // Without the token: an interrupted request must not leave the question whether it was saved.
        await transaction.CommitAsync(CancellationToken.None);
        return status;
    }

    private async Task StartAsync(
        NpgsqlConnection connection,
        bool isReadOnly,
        HttpContext context,
        CancellationToken cancellationToken
    )
    {
        var settings = options.Value;
        await using var command = new NpgsqlCommand(
            "select set_config(name, value, true) from unnest($1, $2) as settings (name, value)",
            connection
        );
        command.Parameters.Add(
            new() { Value = (string[])["transaction_read_only", settings.ActorSetting, .. settings.Settings.Keys] }
        );
        // Empty and not left out, so nothing can remain from somebody else.
        command.Parameters.Add(
            new()
            {
                Value = (string[])
                    [
                        isReadOnly ? "on" : "off",
                        settings.Actor(context) ?? "",
                        .. settings.Settings.Values.Select(read => read(context) ?? ""),
                    ],
            }
        );
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
