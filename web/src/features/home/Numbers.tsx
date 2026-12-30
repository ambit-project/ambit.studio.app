import { useQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { useCan, useMe } from "#/features/auth/authQueries";
import { dashboardQuery } from "#/features/home/homeQueries";
import { Tile } from "#/features/home/Tile";

/** How much waits. Each number leads to where it can be dealt with. */
export function Numbers() {
	const numbers = useQuery(dashboardQuery);
	const { id } = useMe();
	const seesAll = useCan("leads.all");
	// Only a manager can choose a person in the calendar.
	const search = seesAll ? { person: id } : {};
	return (
		<DataState query={numbers}>
			{(row) => (
				<ul aria-label="What waits" className="grid grid-cols-2 gap-3 lg:grid-cols-4">
					<Tile
						name="Overdue tasks"
						value={row?.overdueCount}
						warns
						to="/calendar"
						search={search}
					/>
					<Tile name="Later today" value={row?.todayCount} to="/calendar" search={search} />
					<Tile name="Open leads" value={row?.openLeadsCount} to="/leads" />
					<Tile
						name="Without a next step"
						value={row?.leadsWithoutNextStepCount}
						warns
						to="/leads"
						search={{ view: "list", sort: "nextStepAt", desc: true }}
					/>
				</ul>
			)}
		</DataState>
	);
}
