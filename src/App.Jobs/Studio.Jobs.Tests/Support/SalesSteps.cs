using Npgsql;

namespace Studio.Jobs.Tests.Support;

/// <summary>What a person in sales does before the worker has something to do.</summary>
internal static class SalesSteps
{
    extension(NpgsqlConnection person)
    {
        public Task<Guid> AddCompanyAsync(string name) => person.CreateAsync("crm_app.company_create", new { name });

        /// <summary>With one line, for a new lead of the company.</summary>
        public async Task<Guid> AddApprovedOfferAsync(Guid company)
        {
            var lead = await person.CreateAsync(
                "crm_app.lead_create",
                new
                {
                    company_id = company,
                    title = "A new page",
                    estimated_value = 1m,
                }
            );
            var offer = await person.CreateAsync(
                "crm_app.offer_create",
                new { lead_id = lead, valid_until = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)) }
            );
            await person.CreateAsync(
                "crm_app.offer_line_add",
                new
                {
                    offer_id = offer,
                    description = "Pages",
                    quantity = 1.5m,
                    unit_price = 100m,
                    row_version = await person.VersionAsync(offer),
                }
            );
            await person.StepAsync("offer_approve", offer);
            return offer;
        }

        /// <summary>With the present version.</summary>
        public async Task StepAsync(string procedure, Guid offer, Dictionary<string, object?>? more = null) =>
            await person.CallAsync(
                $"crm_app.{procedure}",
                new Dictionary<string, object?>(more ?? [])
                {
                    ["id"] = offer,
                    ["row_version"] = await person.VersionAsync(offer),
                }
            );

        private Task<long> VersionAsync(Guid offer) =>
            person.OneAsync<long>("select row_version from crm_app.offers where id = @offer", new { offer });
    }

    extension(NpgsqlConnection admin)
    {
        public Task<Guid> DocumentAsync(Guid offer) =>
            admin.OneAsync<Guid>("select id from crm.offer_documents where offer_id = @offer", new { offer });
    }
}
