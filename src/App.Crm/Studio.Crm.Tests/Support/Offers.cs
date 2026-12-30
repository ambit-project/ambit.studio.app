namespace Studio.Crm.Tests.Support;

/// <summary>What a person does with offers, always with the present version.</summary>
internal static class Offers
{
    extension(SalesPerson person)
    {
        public async Task<DateOnly> TodayAsync() =>
            DateOnly.Parse(
                await person.Crm.OneAsync("select (now() at time zone 'Europe/Warsaw')::date::text"),
                System.Globalization.CultureInfo.InvariantCulture
            );

        public async Task<Guid> AddOfferAsync(Guid lead) =>
            (Guid)
                (
                    await person.Crm.CallAsync(
                        "crm_app.offer_create",
                        ("lead_id", lead),
                        ("valid_until", (await person.TodayAsync()).AddDays(30)),
                        ("id", null)
                    )
                )["p_id"]!;

        public async Task<Guid> AddLineAsync(Guid offer, decimal price, decimal quantity = 1) =>
            (Guid)
                (
                    await person.Crm.CallAsync(
                        "crm_app.offer_line_add",
                        ("offer_id", offer),
                        ("description", "A page"),
                        ("quantity", quantity),
                        ("unit_price", price),
                        ("row_version", await person.VersionAsync("offers", offer)),
                        ("id", null)
                    )
                )["p_id"]!;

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

        public async Task OfferAsync(string procedure, Guid offer, params (string Name, object? Value)[] more) =>
            await person.Crm.CallAsync($"crm_app.{procedure}", [.. await person.KeyAsync(offer), .. more]);

        public async Task AssertOfferRefusedAsync(
            string code,
            string? column,
            string procedure,
            Guid offer,
            params (string Name, object? Value)[] more
        ) =>
            await person.Crm.AssertCallRefusedAsync(
                code,
                column,
                $"crm_app.{procedure}",
                [.. await person.KeyAsync(offer), .. more]
            );

        /// <summary>The status and the sum.</summary>
        public Task<string> OfferStateAsync(Guid offer) =>
            person.Crm.OneAsync($"select status || ' ' || net from crm_app.offers where id = '{offer}'");

        private async Task<(string Name, object? Value)[]> KeyAsync(Guid offer) =>
            [("id", offer), ("row_version", await person.VersionAsync("offers", offer))];
    }
}
