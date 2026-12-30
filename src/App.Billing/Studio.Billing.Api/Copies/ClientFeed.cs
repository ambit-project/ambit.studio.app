using Studio.Shared.Feeds;

namespace Studio.Billing.Api.Copies;

/// <summary>Clients come from the CRM, with what has to be on an invoice.</summary>
internal static class ClientFeed
{
    extension(WebApplicationBuilder builder)
    {
        public void AddClientFeed() =>
            builder.AddFeed(
                new Feed(
                    "clients",
                    Take: """
                    select client_id, version, name, is_active, tax_id, address, country_code, email
                    from crm_feed.billing_client_changes_take(@Portion)
                    order by client_id, version
                    """,
                    Waiting: "select crm_feed.billing_client_changes_waiting()",
                    Apply: """
                    call billing_internal.client_apply(
                        @client_id, @version, @name, @is_active, @tax_id, @address, @country_code, @email)
                    """
                )
            );
    }
}
