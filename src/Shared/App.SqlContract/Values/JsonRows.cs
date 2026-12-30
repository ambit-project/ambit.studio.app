using System.Text.Json;
using App.SqlContract.Catalog;
using Npgsql;

namespace App.SqlContract.Values;

/// <summary>Writes rows of the database as JSON.</summary>
internal static class JsonRows
{
    extension(Utf8JsonWriter json)
    {
        public void WriteRow(NpgsqlDataReader row, IEnumerable<(string Name, PgType Type)> columns)
        {
            json.WriteStartObject();
            foreach (var (index, (name, type)) in columns.Index())
            {
                json.WritePropertyName(name);
                json.WriteColumn(row, index, type);
            }
            json.WriteEndObject();
        }

        private void WriteColumn(NpgsqlDataReader row, int index, PgType type)
        {
            if (row.IsDBNull(index))
            {
                json.WriteNullValue();
                return;
            }
            switch (type)
            {
                case { Name: "jsonb" }:
                    json.WriteRawValue(row.GetString(index));
                    break;
                case { Element.Name: "date" }:
                    json.WriteArray(row.GetFieldValue<DateOnly?[]>(index));
                    break;
                case { Element: not null }:
                    json.WriteArray((Array)row.GetValue(index));
                    break;
                default:
                    json.WriteScalar(row.ReadScalar(index, type));
                    break;
            }
        }

        private void WriteArray(Array values)
        {
            json.WriteStartArray();
            foreach (var value in values)
            {
                json.WriteScalar(value);
            }
            json.WriteEndArray();
        }

        private void WriteScalar(object? value)
        {
            switch (value)
            {
                case null or DBNull:
                    json.WriteNullValue();
                    break;
                case bool flag:
                    json.WriteBooleanValue(flag);
                    break;
                case decimal number:
                    json.WriteNumberValue(number);
                    break;
                case short or int or long:
                    json.WriteNumberValue(Convert.ToInt64(value, null));
                    break;
                // Always UTC, so it ends with Z.
                case DateTime time:
                    json.WriteStringValue(time);
                    break;
                case byte[] bytes:
                    json.WriteBase64StringValue(bytes);
                    break;
                default:
                    json.WriteStringValue(Scalar.Write(value));
                    break;
            }
        }
    }

    extension(NpgsqlDataReader row)
    {
        /// <summary>Without asking for the type, a date might come with a time.</summary>
        public object ReadScalar(int index, PgType type) =>
            type.Name == "date" ? row.GetFieldValue<DateOnly>(index) : row.GetValue(index);
    }
}
