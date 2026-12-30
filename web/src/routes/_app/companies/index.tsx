import { createFileRoute } from "@tanstack/react-router";
import { CompaniesPage } from "#/features/companies/CompaniesPage";
import { companyFilters } from "#/features/companies/companyFilters";

export const Route = createFileRoute("/_app/companies/")({
	staticData: { title: "Companies", group: "Sales", permission: "crm.view" },
	validateSearch: companyFilters,
	component: function Companies() {
		const navigate = Route.useNavigate();
		return (
			<CompaniesPage
				filters={Route.useSearch()}
				onFilter={(change) =>
					navigate({
						search: (before) => ({ ...before, page: undefined, ...change }),
						// One step of the Back button leaves the search, not a letter of the text.
						replace: "search" in change,
					})
				}
			/>
		);
	},
});
