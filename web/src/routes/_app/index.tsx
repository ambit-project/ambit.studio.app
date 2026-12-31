import { createFileRoute } from "@tanstack/react-router";
import { RecentActions } from "#/features/actions/RecentActions";
import { DueActivities } from "#/features/activities/lists/DueActivities";
import { LateClients } from "#/features/billing/receivables/LateClients";
import { HomePage } from "#/features/home/HomePage";
import { Pipeline } from "#/features/leads/board/Pipeline";
import { WaitingLeads } from "#/features/leads/list/WaitingLeads";
import { MyProjects } from "#/features/projects/list/MyProjects";
import { SoonRenewals } from "#/features/projects/renewals/SoonRenewals";
import { SalesChart } from "#/features/reports/SalesChart";
import { useMenu } from "#/features/shell/useMenu";

export const Route = createFileRoute("/_app/")({
	staticData: { title: "Home" },
	component: function Home() {
		const pages = useMenu()
			.flatMap((group) => group.pages)
			.filter(({ to, allowed }) => allowed && to !== "/");
		return (
			<HomePage
				pages={pages}
				sales={
					<>
						<div className="grid gap-4 xl:grid-cols-3">
							<div className="grid min-w-0 xl:col-span-2">
								<SalesChart />
							</div>
							<Pipeline />
						</div>
						<div className="grid items-start gap-4 xl:grid-cols-3">
							<div className="grid min-w-0 gap-4 xl:col-span-2">
								<DueActivities />
								<WaitingLeads />
							</div>
							<RecentActions />
						</div>
					</>
				}
				delivery={
					<>
						<SoonRenewals />
						<MyProjects />
					</>
				}
				billing={<LateClients />}
			/>
		);
	},
});
