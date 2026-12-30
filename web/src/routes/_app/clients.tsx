import { createFileRoute } from "@tanstack/react-router";
import { ClientsPage } from "#/features/clients/ClientsPage";
import { clientFilters } from "#/features/clients/clientFilters";

export const Route = createFileRoute("/_app/clients")({
	staticData: { title: "Clients", group: "Delivery", permission: "delivery.view" },
	validateSearch: clientFilters,
	component: function Clients() {
		const navigate = Route.useNavigate();
		return (
			<ClientsPage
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
