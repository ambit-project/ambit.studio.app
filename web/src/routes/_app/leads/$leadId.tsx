import { createFileRoute } from "@tanstack/react-router";
import { ActivitiesAbout } from "#/features/activities/lists/ActivitiesAbout";
import { LeadPage } from "#/features/leads/LeadPage";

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
				<ActivitiesAbout about={{ leadId }} />
			</LeadPage>
		);
	},
});
