import { createFileRoute } from "@tanstack/react-router";
import { DueActivities } from "#/features/activities/lists/DueActivities";
import { LateClients } from "#/features/billing/receivables/LateClients";
import { HomePage } from "#/features/home/HomePage";
import { WaitingLeads } from "#/features/leads/list/WaitingLeads";
import { MyProjects } from "#/features/projects/list/MyProjects";
import { SoonRenewals } from "#/features/projects/renewals/SoonRenewals";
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
						<DueActivities />
						<WaitingLeads />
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
