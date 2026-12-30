import { createFileRoute } from "@tanstack/react-router";
import { ProjectPage } from "#/features/projects/ProjectPage";

export const Route = createFileRoute("/_app/projects/$projectId")({
	staticData: {
		title: "Project",
		group: "Delivery",
		parent: { to: "/projects", title: "Projects" },
		permission: "delivery.view",
	},
	component: function Project() {
		const { projectId } = Route.useParams();
		// Another project starts from the beginning, with no window left open.
		return <ProjectPage key={projectId} id={projectId} />;
	},
});
