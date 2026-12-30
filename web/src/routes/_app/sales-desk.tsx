import { createFileRoute } from "@tanstack/react-router";
import { deskFilters } from "#/features/actions/deskFilters";
import { SalesDesk } from "#/routes/_app/-SalesDesk";

export const Route = createFileRoute("/_app/sales-desk")({
	staticData: { title: "Sales desk", group: "Sales", permission: "crm.view" },
	validateSearch: deskFilters,
	component: function Desk() {
		const navigate = Route.useNavigate();
		return (
			<SalesDesk
				filters={Route.useSearch()}
				onFilter={(change) =>
					navigate({ search: (before) => ({ ...before, ...change }), resetScroll: false })
				}
			/>
		);
	},
});
