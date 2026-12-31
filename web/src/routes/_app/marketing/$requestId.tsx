import { createFileRoute } from "@tanstack/react-router";
import { RequestPage } from "#/features/marketing/RequestPage";

export const Route = createFileRoute("/_app/marketing/$requestId")({
	staticData: {
		title: "Request",
		group: "Marketing",
		parent: { to: "/marketing", title: "Requests" },
		permission: "marketing.view",
	},
	component: function Request() {
		const { requestId } = Route.useParams();
		// Another request starts from the beginning, with no window left open.
		return <RequestPage key={requestId} id={requestId} />;
	},
});
