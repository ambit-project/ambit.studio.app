import { createFileRoute } from "@tanstack/react-router";
import { DueActivities } from "#/features/activities/lists/DueActivities";
import { HomePage } from "#/features/home/HomePage";
import { WaitingLeads } from "#/features/leads/list/WaitingLeads";
import { useMenu } from "#/features/shell/useMenu";

export const Route = createFileRoute("/_app/")({
	staticData: { title: "Home" },
	component: function Home() {
		const pages = useMenu()
			.flatMap((group) => group.pages)
			.filter(({ to }) => to !== "/");
		return (
			<HomePage pages={pages}>
				<DueActivities />
				<WaitingLeads />
			</HomePage>
		);
	},
});
