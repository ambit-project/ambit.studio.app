import { createFileRoute } from "@tanstack/react-router";
import { ProspectsPage } from "#/features/prospects/ProspectsPage";
import { prospectFilters } from "#/features/prospects/prospectFilters";

export const Route = createFileRoute("/_app/prospects/")({
	staticData: { title: "Prospects", group: "Sales", permission: "prospects.view" },
	validateSearch: prospectFilters,
	component: function Prospects() {
		const navigate = Route.useNavigate();
		return (
			<ProspectsPage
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
