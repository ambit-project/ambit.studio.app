import { createFileRoute } from "@tanstack/react-router";
import { ActivityPage } from "#/features/actions/report/ActivityPage";
import { activityFilters } from "#/features/actions/report/activityFilters";

export const Route = createFileRoute("/_app/sales-activity")({
	staticData: { title: "Sales activity", group: "Sales", permission: "crm.view" },
	validateSearch: activityFilters,
	component: function SalesActivity() {
		const navigate = Route.useNavigate();
		return (
			<ActivityPage
				filters={Route.useSearch()}
				onFilter={(change) =>
					navigate({ search: (before) => ({ ...before, ...change }), resetScroll: false })
				}
			/>
		);
	},
});
