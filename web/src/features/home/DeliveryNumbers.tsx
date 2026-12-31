import { useQuery } from "@tanstack/react-query";
import { deliveryDashboardQuery } from "#/api/dashboardQueries";
import { DataState } from "#/components/data/DataState";
import { useMe } from "#/features/auth/authQueries";
import { Tile, Tiles } from "#/features/home/Tile";

/** Projects are of this person, and renewals of everybody. */
export function DeliveryNumbers() {
	const numbers = useQuery(deliveryDashboardQuery);
	const mine = { manager: useMe().id, status: "open", sort: "endsOn" } as const;
	return (
		<DataState query={numbers}>
			{(row) => (
				<Tiles label="Projects and renewals">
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
				</Tiles>
			)}
		</DataState>
	);
}
