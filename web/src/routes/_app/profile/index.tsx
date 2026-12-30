import { createFileRoute } from "@tanstack/react-router";
import { useMe } from "#/features/auth/authQueries";
import { ProfilePage } from "#/features/profile/ProfilePage";

export const Route = createFileRoute("/_app/profile/")({
	staticData: { title: "Your profile" },
	component: function OwnProfile() {
		return <ProfilePage id={useMe().id} />;
	},
});
