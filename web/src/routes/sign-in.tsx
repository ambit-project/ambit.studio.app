import { createFileRoute, redirect } from "@tanstack/react-router";
import { z } from "zod";
import { meQuery } from "#/features/auth/authQueries";
import { returnAddress } from "#/features/auth/returnAddress";
import { SignInPage } from "#/features/auth/SignInPage";
import { isSignedOut } from "#/features/auth/session";

const search = z.object({
	redirect: z.string().optional().catch(undefined),
	reason: z.enum(["expired"]).optional().catch(undefined),
});

export const Route = createFileRoute("/sign-in")({
	staticData: { title: "Sign in" },
	validateSearch: search,
	beforeLoad: async ({ context, search }) => {
		try {
			await context.queryClient.query({ ...meQuery, staleTime: 0 });
		} catch (error) {
			if (isSignedOut(error)) {
				return;
			}
			throw error;
		}
		throw redirect({ href: returnAddress(search.redirect), replace: true });
	},
	component: function SignIn() {
		const { redirect: address, reason } = Route.useSearch();
		return <SignInPage returnTo={returnAddress(address)} expired={reason === "expired"} />;
	},
});
