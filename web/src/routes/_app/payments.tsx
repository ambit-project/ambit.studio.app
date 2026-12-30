import { createFileRoute } from "@tanstack/react-router";
import { PaymentsPage } from "#/features/billing/payments/PaymentsPage";
import { paymentFilters } from "#/features/billing/payments/paymentFilters";

export const Route = createFileRoute("/_app/payments")({
	staticData: { title: "Payments", group: "Billing", permission: "billing.view" },
	validateSearch: paymentFilters,
	component: function Payments() {
		const navigate = Route.useNavigate();
		return (
			<PaymentsPage
				filters={Route.useSearch()}
				onFilter={(change) =>
					navigate({
						search: (before) => ({ ...before, page: undefined, ...change }),
						// One step of the Back button leaves the search, not a letter of the text.
						replace: "search" in change,
					})
				}
			/>
		);
	},
});
