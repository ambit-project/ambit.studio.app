import { createFileRoute } from "@tanstack/react-router";
import { OffersPage } from "#/features/offers/OffersPage";
import { offerFilters } from "#/features/offers/offerFilters";

export const Route = createFileRoute("/_app/offers/")({
	staticData: { title: "Offers", group: "Sales", permission: "crm.view" },
	validateSearch: offerFilters,
	component: function Offers() {
		const navigate = Route.useNavigate();
		return (
			<OffersPage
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
