import { createFileRoute } from "@tanstack/react-router";
import { z } from "zod";
import { ToInvoicePage } from "#/features/billing/charges/ToInvoicePage";

export const Route = createFileRoute("/_app/to-invoice")({
	staticData: { title: "To invoice", group: "Billing", permission: "billing.view" },
	validateSearch: z.object({ view: z.literal("skipped").optional().catch(undefined) }),
	component: function ToInvoice() {
		const navigate = Route.useNavigate();
		const { view = "waiting" } = Route.useSearch();
		return (
			<ToInvoicePage
				// The message about drafts belongs to one view.
				key={view}
				view={view}
				onView={(next) => navigate({ search: { view: next === "skipped" ? next : undefined } })}
			/>
		);
	},
});
