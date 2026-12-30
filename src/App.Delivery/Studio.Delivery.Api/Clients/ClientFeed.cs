using Studio.Shared.Feeds;

namespace Studio.Delivery.Api.Clients;

/// <summary>Clients come from the CRM. Projects can be only for them.</summary>
internal static class ClientFeed
{
    extension(WebApplicationBuilder builder)
    {
        public void AddClientFeed() =>
            builder.AddFeed(
                new Feed(
                    "clients",
                    Take: """
                    select client_id, version, name, is_active from crm_feed.client_changes_take(@Portion)
                    order by client_id, version
                    """,
                    Waiting: "select crm_feed.client_changes_waiting()",
                    Apply: "call delivery_internal.client_apply(@client_id, @version, @name, @is_active)"
                )
            );
    }
}
