import { createFileRoute } from "@tanstack/react-router";
import { CalendarPage } from "#/features/activities/calendar/CalendarPage";
import { calendarFilters } from "#/features/activities/calendar/calendarFilters";

export const Route = createFileRoute("/_app/calendar")({
	staticData: { title: "Calendar", group: "Sales", permission: "crm.view" },
	validateSearch: calendarFilters,
	component: function Calendar() {
		const navigate = Route.useNavigate();
		return (
			<CalendarPage
				filters={Route.useSearch()}
				onFilter={(change) => navigate({ search: (before) => ({ ...before, ...change }) })}
			/>
		);
	},
});
