import { createFileRoute } from "@tanstack/react-router";
import { InvoicesPage } from "#/features/billing/invoices/InvoicesPage";
import { invoiceFilters } from "#/features/billing/invoices/invoiceFilters";

export const Route = createFileRoute("/_app/invoices/")({
	staticData: { title: "Invoices", group: "Billing", permission: "billing.view" },
	validateSearch: invoiceFilters,
	component: function Invoices() {
		const navigate = Route.useNavigate();
		return (
			<InvoicesPage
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
