import { createFileRoute } from "@tanstack/react-router";
import { z } from "zod";
import { ChangePasswordPage } from "#/features/auth/ChangePasswordPage";
import { requireMe } from "#/features/auth/requireMe";
import { returnAddress } from "#/features/auth/returnAddress";

export const Route = createFileRoute("/change-password")({
	staticData: { title: "Change password" },
	validateSearch: z.object({ redirect: z.string().optional().catch(undefined) }),
	beforeLoad: async ({ context, location }) => {
		await requireMe(context.queryClient, location.href);
	},
	component: function ChangePassword() {
		return <ChangePasswordPage returnTo={returnAddress(Route.useSearch().redirect)} />;
	},
});
