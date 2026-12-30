import { createFileRoute } from "@tanstack/react-router";
import { RenewalsPage } from "#/features/projects/renewals/RenewalsPage";
import { renewalFilters } from "#/features/projects/renewals/renewalFilters";

export const Route = createFileRoute("/_app/renewals")({
	staticData: { title: "Renewals", group: "Delivery", permission: "delivery.view" },
	validateSearch: renewalFilters,
	component: function Renewals() {
		const navigate = Route.useNavigate();
		const { days = 60 } = Route.useSearch();
		return (
			<RenewalsPage
				days={days}
				onDays={(next) => navigate({ search: { days: next === 60 ? undefined : next } })}
			/>
		);
	},
});
