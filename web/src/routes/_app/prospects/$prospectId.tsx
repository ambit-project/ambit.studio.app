import { createFileRoute } from "@tanstack/react-router";
import { ProspectPage } from "#/features/prospects/ProspectPage";

export const Route = createFileRoute("/_app/prospects/$prospectId")({
	staticData: {
		title: "Prospect",
		group: "Sales",
		parent: { to: "/prospects", title: "Prospects" },
		permission: "prospects.view",
	},
	component: function Prospect() {
		const { prospectId } = Route.useParams();
		// Another prospect starts from the beginning, with no window left open.
		return <ProspectPage key={prospectId} id={prospectId} />;
	},
});
