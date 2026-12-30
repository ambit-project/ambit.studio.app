import type { BillingInvoicesRow } from "#/api/generated/billing/models";
import { StatusMark } from "#/components/data/StatusMark";
import { isCorrection, STATUSES, type Status } from "#/features/billing/invoices/statuses";

/** Nobody waits for a payment of a correction, so it has a calm colour. */
export function InvoiceMark({ invoice }: { invoice: BillingInvoicesRow }) {
	const { name, tone } = STATUSES[invoice.status as Status];
	return (
		<StatusMark tone={isCorrection(invoice) && invoice.number ? "neutral" : tone}>
			{name}
		</StatusMark>
	);
}
