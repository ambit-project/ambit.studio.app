import { createFileRoute } from "@tanstack/react-router";
import { LeadsPage } from "#/features/leads/LeadsPage";
import { leadFilters } from "#/features/leads/leadFilters";

export const Route = createFileRoute("/_app/leads/")({
	staticData: { title: "Leads", group: "Sales", permission: "crm.view" },
	validateSearch: leadFilters,
	component: function Leads() {
		const navigate = Route.useNavigate();
		return (
			<LeadsPage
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
