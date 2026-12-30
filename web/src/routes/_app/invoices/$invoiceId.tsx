import { createFileRoute } from "@tanstack/react-router";
import { InvoicePage } from "#/features/billing/invoice/InvoicePage";

export const Route = createFileRoute("/_app/invoices/$invoiceId")({
	staticData: {
		title: "Invoice",
		group: "Billing",
		parent: { to: "/invoices", title: "Invoices" },
		permission: "billing.view",
	},
	component: function Invoice() {
		const { invoiceId } = Route.useParams();
		// Another invoice starts from the beginning, with no window left open.
		return <InvoicePage key={invoiceId} id={invoiceId} />;
	},
});
