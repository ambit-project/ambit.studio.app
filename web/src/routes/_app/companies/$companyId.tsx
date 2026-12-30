import { createFileRoute } from "@tanstack/react-router";
import { ActivitiesAbout } from "#/features/activities/lists/ActivitiesAbout";
import { CompanyPage } from "#/features/companies/CompanyPage";
import { CompanyContacts } from "#/features/contacts/CompanyContacts";
import { CompanyLeads } from "#/features/leads/list/CompanyLeads";
import { CompanyNotes } from "#/features/notes/CompanyNotes";

export const Route = createFileRoute("/_app/companies/$companyId")({
	staticData: {
		title: "Company",
		group: "Sales",
		parent: { to: "/companies", title: "Companies" },
		permission: "crm.view",
	},
	component: function Company() {
		const { companyId } = Route.useParams();
		// Another company starts from the beginning, with no window left open.
		return (
			<CompanyPage key={companyId} id={companyId}>
				<CompanyContacts companyId={companyId} />
				<CompanyLeads companyId={companyId} />
				<ActivitiesAbout about={{ companyId }} />
				<CompanyNotes companyId={companyId} />
			</CompanyPage>
		);
	},
});
