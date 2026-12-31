import { createFileRoute } from "@tanstack/react-router";
import { BackgroundTasksPage } from "#/features/jobs/BackgroundTasksPage";

export const Route = createFileRoute("/_app/background-tasks")({
	staticData: { title: "Background tasks", group: "Administration", permission: "jobs.view" },
	component: BackgroundTasksPage,
});
