import { createFileRoute } from "@tanstack/react-router";
import { z } from "zod";
import { ReceivablesPage } from "#/features/billing/receivables/ReceivablesPage";

export const Route = createFileRoute("/_app/receivables/")({
	staticData: { title: "Receivables", group: "Billing", permission: "billing.view" },
	validateSearch: z.object({ day: z.iso.date().optional().catch(undefined) }),
	component: function Receivables() {
		const navigate = Route.useNavigate();
		return (
			<ReceivablesPage
				day={Route.useSearch().day}
				onDay={(day) => navigate({ search: { day }, replace: true })}
			/>
		);
	},
});
