using Studio.Shared.Feeds;

namespace Studio.Billing.Api.Copies;

/// <summary>Delivery decides what has to be paid for. Here it only gets on an invoice.</summary>
internal static class ChargeFeed
{
    extension(WebApplicationBuilder builder)
    {
        public void AddChargeFeed() =>
            builder.AddFeed(
                new Feed(
                    "charges",
                    Take: """
                    select id, client_id, service_id, project_code, name, domain_name, net_price, currency_code, period_from,
                           period_to, charged_at
                    from delivery_feed.charges_take(@Portion)
                    order by id
                    """,
                    Waiting: "select delivery_feed.charges_waiting()",
                    Apply: """
                    call billing_internal.charge_apply(
                        @id, @client_id, @service_id, @project_code, @name, @domain_name, @net_price, @currency_code,
                        @period_from, @period_to, @charged_at)
                    """
                )
            );
    }
}
