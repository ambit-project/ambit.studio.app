import { createFileRoute } from "@tanstack/react-router";
import { ActivitiesAbout } from "#/features/activities/lists/ActivitiesAbout";
import { LeadPage } from "#/features/leads/LeadPage";
import { LeadOffers } from "#/features/offers/LeadOffers";

export const Route = createFileRoute("/_app/leads/$leadId")({
	staticData: {
		title: "Lead",
		group: "Sales",
		parent: { to: "/leads", title: "Leads" },
		permission: "crm.view",
	},
	component: function Lead() {
		const { leadId } = Route.useParams();
		return (
			<LeadPage key={leadId} id={leadId}>
				{(lead) => (
					<>
						<LeadOffers lead={lead} />
						<ActivitiesAbout about={{ leadId }} />
					</>
				)}
			</LeadPage>
		);
	},
});
