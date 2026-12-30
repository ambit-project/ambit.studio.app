import { createFileRoute, notFound } from "@tanstack/react-router";
import { DEMO } from "#/features/auth/demo";
import { QuickLoginPage } from "#/features/auth/QuickLoginPage";

export const Route = createFileRoute("/quicklogin")({
	staticData: { title: "Quick login" },
	beforeLoad: () => {
		if (!DEMO.password) {
			throw notFound();
		}
	},
	component: QuickLoginPage,
});
