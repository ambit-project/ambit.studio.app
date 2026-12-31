namespace Studio.Crm.Tests.Support;

/// <summary>What a person does with prospects, always with the present version.</summary>
internal static class Prospects
{
    extension(SalesPerson person)
    {
        public Task<Guid> AddProspectAsync(Dictionary<string, object?>? more = null) =>
            person.Crm.CreateAsync(
                "presales_app.prospect_create",
                new Dictionary<string, object?>(more ?? [])
                {
                    ["name"] = more?.GetValueOrDefault("name") ?? "Oak",
                    ["temperature"] = more?.GetValueOrDefault("temperature") ?? "hot",
                }
            );

        public async Task ProspectAsync(string step, Guid prospect, Dictionary<string, object?>? more = null) =>
            await person.Crm.CallAsync(
                $"presales_app.prospect_{step}",
                await person.WithProspectAsync(prospect, more),
                ResultsOf(step)
            );

        /// <summary>Returns the company.</summary>
        public async Task<Guid> ConvertAsync(Guid prospect, Dictionary<string, object?>? more = null) =>
            (
                await person.Crm.CallAsync(
                    "presales_app.prospect_convert",
                    await person.WithProspectAsync(prospect, new(more ?? []) { ["name"] = "Oak Ltd" }),
                    "company_id"
                )
            ).Get<Guid>("company_id");

        public async Task AssertProspectRefusedAsync(
            string code,
            string? column,
            string step,
            Guid prospect,
            Dictionary<string, object?>? more = null
        ) =>
            await person.Crm.AssertCallRefusedAsync(
                code,
                column,
                $"presales_app.prospect_{step}",
                await person.WithProspectAsync(prospect, more),
                ResultsOf(step)
            );

        /// <summary>The state, the name of the person and whether there is a company.</summary>
        public Task<string> ProspectStateAsync(Guid prospect) =>
            person.Crm.OneAsync<string>(
                """
                select concat_ws(' ', status, taker_id, case when company_id is not null then 'company' end)
                from presales_app.prospects where id = @prospect
                """,
                new { prospect }
            );

        public Task<long> ProspectVersionAsync(Guid prospect) =>
            person.Crm.OneAsync<long>(
                "select coalesce(max(row_version), 0) from presales_app.prospects where id = @prospect",
                new { prospect }
            );

        private async Task<Dictionary<string, object?>> WithProspectAsync(
            Guid prospect,
            Dictionary<string, object?>? more
        ) => new(more ?? []) { ["id"] = prospect, ["row_version"] = await person.ProspectVersionAsync(prospect) };
    }

    private static string[] ResultsOf(string step) => step == "convert" ? ["company_id"] : [];
}
