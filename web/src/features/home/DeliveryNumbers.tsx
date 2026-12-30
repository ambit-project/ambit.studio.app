import { useQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { useMe } from "#/features/auth/authQueries";
import { deliveryDashboardQuery } from "#/features/home/homeQueries";
import { Tile } from "#/features/home/Tile";

/** Projects are of this person, and renewals of everybody. */
export function DeliveryNumbers() {
	const numbers = useQuery(deliveryDashboardQuery);
	const mine = { manager: useMe().id, status: "open", sort: "endsOn" } as const;
	return (
		<DataState query={numbers}>
			{(row) => (
				<ul aria-label="Projects and renewals" className="grid grid-cols-2 gap-3 lg:grid-cols-4">
					<Tile
						name="My open projects"
						value={row?.openProjectsCount}
						to="/projects"
						search={mine}
					/>
					<Tile
						name="Past their end"
						value={row?.lateProjectsCount}
						warns
						to="/projects"
						search={mine}
					/>
					<Tile
						name="Overdue renewals"
						value={row?.overdueRenewalsCount}
						warns
						to="/renewals"
						search={{ days: 14 }}
					/>
					<Tile
						name="Renewals in 14 days"
						value={row?.comingRenewalsCount}
						to="/renewals"
						search={{ days: 14 }}
					/>
				</ul>
			)}
		</DataState>
	);
}
