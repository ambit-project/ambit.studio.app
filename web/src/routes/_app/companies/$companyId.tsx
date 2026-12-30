import { createFileRoute } from "@tanstack/react-router";
import { CompanyPage } from "#/features/companies/CompanyPage";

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
		return <CompanyPage key={companyId} id={companyId} />;
	},
});
