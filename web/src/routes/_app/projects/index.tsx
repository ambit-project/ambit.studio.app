import { createFileRoute } from "@tanstack/react-router";
import { ProjectsPage } from "#/features/projects/ProjectsPage";
import { projectFilters } from "#/features/projects/projectFilters";

export const Route = createFileRoute("/_app/projects/")({
	staticData: { title: "Projects", group: "Delivery", permission: "delivery.view" },
	validateSearch: projectFilters,
	component: function Projects() {
		const navigate = Route.useNavigate();
		return (
			<ProjectsPage
				filters={Route.useSearch()}
				onFilter={(change) =>
					navigate({
						search: (before) => ({ ...before, page: undefined, ...change }),
						// One step of the Back button leaves the search, not a letter of the text.
						replace: "search" in change,
					})
				}
			/>
		);
	},
});
