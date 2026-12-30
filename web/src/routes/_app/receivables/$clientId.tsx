import { createFileRoute } from "@tanstack/react-router";
import { z } from "zod";
import { AccountPage } from "#/features/billing/account/AccountPage";

export const Route = createFileRoute("/_app/receivables/$clientId")({
	staticData: {
		title: "Client account",
		group: "Billing",
		parent: { to: "/receivables", title: "Receivables" },
		permission: "billing.view",
	},
	validateSearch: z.object({ currency: z.enum(["EUR", "USD"]).optional().catch(undefined) }),
	component: function Account() {
		const { clientId } = Route.useParams();
		const { currency = "PLN" } = Route.useSearch();
		const navigate = Route.useNavigate();
		return (
			<AccountPage
				key={clientId}
				id={clientId}
				currency={currency}
				onCurrency={(next) => navigate({ search: { currency: next === "PLN" ? undefined : next } })}
			/>
		);
	},
});
