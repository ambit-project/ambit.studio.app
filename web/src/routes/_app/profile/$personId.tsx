import { createFileRoute } from "@tanstack/react-router";
import { ProfilePage } from "#/features/profile/ProfilePage";

export const Route = createFileRoute("/_app/profile/$personId")({
	staticData: {
		title: "Profile",
		group: "Administration",
		parent: { to: "/accounts", title: "Accounts" },
		permission: "accounts.manage",
	},
	component: function Profile() {
		const { personId } = Route.useParams();
		// Another person starts from the beginning, with no window left open.
		return <ProfilePage key={personId} id={personId} />;
	},
});
