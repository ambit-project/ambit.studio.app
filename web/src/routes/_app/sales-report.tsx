import { createFileRoute } from "@tanstack/react-router";
import { reportFilters } from "#/features/reports/reportFilters";
import { SalesReportPage } from "#/features/reports/SalesReportPage";

export const Route = createFileRoute("/_app/sales-report")({
	staticData: { title: "Sales report", group: "Sales", permission: "crm.view" },
	validateSearch: reportFilters,
	component: function SalesReport() {
		const navigate = Route.useNavigate();
		return (
			<SalesReportPage
				filters={Route.useSearch()}
				onFilter={(change) => navigate({ search: (before) => ({ ...before, ...change }) })}
			/>
		);
	},
});
