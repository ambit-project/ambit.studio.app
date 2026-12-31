namespace Studio.Crm.Tests.Support;

/// <summary>What a person does with offers, always with the present version.</summary>
internal static class Offers
{
    extension(SalesPerson person)
    {
        public Task<DateOnly> TodayAsync() =>
            person.Crm.OneAsync<DateOnly>("select (now() at time zone 'Europe/Warsaw')::date");

        public async Task<Guid> AddOfferAsync(Guid lead) =>
            await person.Crm.CreateAsync(
                "crm_app.offer_create",
                new { lead_id = lead, valid_until = (await person.TodayAsync()).AddDays(30) }
            );

        public async Task<Guid> AddLineAsync(Guid offer, decimal price, decimal quantity = 1) =>
            await person.Crm.CreateAsync(
                "crm_app.offer_line_add",
                new
                {
                    offer_id = offer,
                    description = "A page",
                    quantity,
                    unit_price = price,
                    row_version = await person.VersionAsync("offers", offer),
                }
            );

        /// <summary>With one line, after all the steps up to the status.</summary>
        public async Task<Guid> AddOfferAsync(Guid lead, string status, decimal price = 100)
        {
            var offer = await person.AddOfferAsync(lead);
            await person.AddLineAsync(offer, price);
            string[] steps = status switch
            {
                "draft" => [],
                "approved" => ["offer_approve"],
                "sent" => ["offer_approve", "offer_mark_sent"],
                "won" => ["offer_approve", "offer_mark_sent", "offer_win"],
                _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
            };
            foreach (var step in steps)
            {
                await person.OfferAsync(step, offer);
            }
            return offer;
        }

        public async Task OfferAsync(string procedure, Guid offer, Dictionary<string, object?>? more = null) =>
            await person.Crm.CallAsync($"crm_app.{procedure}", await person.WithKeyAsync(offer, more));

        public async Task AssertOfferRefusedAsync(
            string code,
            string? column,
            string procedure,
            Guid offer,
            Dictionary<string, object?>? more = null
        ) =>
            await person.Crm.AssertCallRefusedAsync(
                code,
                column,
                $"crm_app.{procedure}",
                await person.WithKeyAsync(offer, more)
            );

        /// <summary>The status and the sum.</summary>
        public Task<string> OfferStateAsync(Guid offer) =>
            person.Crm.OneAsync<string>(
                "select status || ' ' || net from crm_app.offers where id = @offer",
                new { offer }
            );

        private async Task<Dictionary<string, object?>> WithKeyAsync(Guid offer, Dictionary<string, object?>? more) =>
            new(more ?? []) { ["id"] = offer, ["row_version"] = await person.VersionAsync("offers", offer) };
    }
}
