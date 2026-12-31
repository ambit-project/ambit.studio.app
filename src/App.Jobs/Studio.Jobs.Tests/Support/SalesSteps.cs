using System.Globalization;
using Npgsql;

namespace Studio.Jobs.Tests.Support;

/// <summary>What a person in sales does before the worker has something to do.</summary>
internal static class SalesSteps
{
    extension(NpgsqlConnection person)
    {
        public async Task<Guid> AddCompanyAsync(string name) =>
            (Guid)(await person.CallAsync("crm_app.company_create", ("name", name), ("id", null)))["p_id"]!;

        /// <summary>With one line, for a new lead of the company.</summary>
        public async Task<Guid> AddApprovedOfferAsync(Guid company)
        {
            var lead = (Guid)
                (
                    await person.CallAsync(
                        "crm_app.lead_create",
                        ("company_id", company),
                        ("title", "A new page"),
                        ("estimated_value", 1m),
                        ("id", null)
                    )
                )["p_id"]!;
            var offer = (Guid)
                (
                    await person.CallAsync(
                        "crm_app.offer_create",
                        ("lead_id", lead),
                        ("valid_until", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30))),
                        ("id", null)
                    )
                )["p_id"]!;
            await person.CallAsync(
                "crm_app.offer_line_add",
                ("offer_id", offer),
                ("description", "Pages"),
                ("quantity", 1.5m),
                ("unit_price", 100m),
                ("row_version", await person.VersionAsync(offer)),
                ("id", null)
            );
            await person.StepAsync("offer_approve", offer);
            return offer;
        }

        /// <summary>With the present version.</summary>
        public async Task StepAsync(string procedure, Guid offer, params (string Name, object? Value)[] more) =>
            await person.CallAsync(
                $"crm_app.{procedure}",
                [("id", offer), ("row_version", await person.VersionAsync(offer)), .. more]
            );

        private async Task<long> VersionAsync(Guid offer) =>
            long.Parse(
                await person.OneAsync($"select row_version::text from crm_app.offers where id = '{offer}'"),
                CultureInfo.InvariantCulture
            );
    }

    extension(NpgsqlConnection admin)
    {
        public async Task<Guid> DocumentAsync(Guid offer) =>
            Guid.Parse(await admin.OneAsync($"select id::text from crm.offer_documents where offer_id = '{offer}'"));
    }
}
