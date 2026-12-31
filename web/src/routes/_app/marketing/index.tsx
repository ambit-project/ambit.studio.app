import { createFileRoute } from "@tanstack/react-router";
import { RequestsPage } from "#/features/marketing/RequestsPage";
import { requestFilters } from "#/features/marketing/requestFilters";

export const Route = createFileRoute("/_app/marketing/")({
	staticData: { title: "Requests", group: "Marketing", permission: "marketing.view" },
	validateSearch: requestFilters,
	component: function Requests() {
		const navigate = Route.useNavigate();
		return (
			<RequestsPage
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
