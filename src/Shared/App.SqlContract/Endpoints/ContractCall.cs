using System.Text.Json;
using App.SqlContract.Catalog;
using App.SqlContract.Values;
using Npgsql;
using NpgsqlTypes;

namespace App.SqlContract.Endpoints;

/// <summary>What to run, and how to make an answer of it.</summary>
/// <param name="AnswerAsync">Writes the body and returns the status.</param>
internal sealed record ContractCall(
    NpgsqlCommand Command,
    bool IsReadOnly,
    Func<NpgsqlDataReader, Utf8JsonWriter, CancellationToken, Task<int>> AnswerAsync
);

internal static class CallParameters
{
    extension(NpgsqlCommand command)
    {
        /// <summary>Values only go this way. Returns the place for the text of the command.</summary>
        public string Add(PgType type, object? value)
        {
            if ((type.Composite ?? type.Element?.Composite) is { } composite)
            {
                return $"{command.Add(NpgsqlDbType.Text, value)}::{composite.SqlName}{(type.Element is null ? "" : "[]")}";
            }
            return command.Add(
                // ReSharper disable once BitwiseOperatorOnEnumWithoutFlags - this is how Npgsql names arrays.
                type.Element
                    is { } element
                    ? NpgsqlDbType.Array | Scalar.Of(element.Name).DbType
                    : Scalar.Of(type.Name).DbType,
                value
            );
        }

        public string Add(NpgsqlDbType type, object? value)
        {
            command.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = type, Value = value ?? DBNull.Value });
            return $"${command.Parameters.Count}";
        }
    }
}
