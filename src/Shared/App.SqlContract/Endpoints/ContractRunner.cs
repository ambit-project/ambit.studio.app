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
        var status = await RunAsync(call, options.Value.Actor(context), body, context.RequestAborted);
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
        string? actor,
        IBufferWriter<byte> body,
        CancellationToken cancellationToken
    )
    {
        await using var connection = await db.OpenConnectionAsync(cancellationToken);
        // Rolled back when disposed without a commit.
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await StartAsync(connection, call.IsReadOnly, actor, cancellationToken);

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
        string? actor,
        CancellationToken cancellationToken
    )
    {
        await using var command = new NpgsqlCommand(
            "select set_config('transaction_read_only', $1, true), set_config($2, $3, true)",
            connection
        );
        command.Parameters.Add(new() { Value = isReadOnly ? "on" : "off" });
        command.Parameters.Add(new() { Value = options.Value.ActorSetting });
        // Empty and not left out, so nothing can remain from somebody else.
        command.Parameters.Add(new() { Value = actor ?? "" });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
