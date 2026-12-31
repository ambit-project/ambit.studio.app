import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import type { BillingInvoicesRow } from "#/api/generated/billing/models";
import { DetailRow } from "#/components/data/DetailRow";
import { cents } from "#/components/data/numbers";
import { Section } from "#/components/layout/Section";
import { dayText } from "#/components/moments/days";
import { AccountLink } from "#/features/billing/account/AccountLink";
import { correctionsQuery } from "#/features/billing/invoice/oneInvoiceQueries";
import { InvoiceLink } from "#/features/billing/invoices/InvoiceList";
import { isCorrection } from "#/features/billing/invoices/statuses";

/** What is not printed: how much is paid, and what belongs together. */
export function InvoiceDetails({ invoice }: { invoice: BillingInvoicesRow }) {
	const sum = (value: number | null) => (
		<span className="font-mono text-xs">
			{cents(value)} {invoice.currencyCode}
		</span>
	);
	return (
		<Section title="Details">
			<dl className="grid gap-2">
				<DetailRow name="Client">
					<AccountLink {...invoice} />
				</DetailRow>
				{isCorrection(invoice) ? (
					<>
						<DetailRow name="Corrects">
							<Link
								to="/invoices/$invoiceId"
								params={{ invoiceId: invoice.correctedInvoiceId ?? "" }}
								className="font-medium text-foreground underline-offset-4 hover:underline"
							>
								{invoice.correctedNumber}
							</Link>
						</DetailRow>
						<DetailRow name="Reason">{invoice.reason}</DetailRow>
					</>
				) : (
					invoice.number && (
						<>
							<DetailRow name="Due">{invoice.dueOn && dayText(invoice.dueOn)}</DetailRow>
							{invoice.grossAfterCorrections !== invoice.gross && (
								<DetailRow name="After corrections">{sum(invoice.grossAfterCorrections)}</DetailRow>
							)}
							<DetailRow name="Paid">{sum(invoice.paid)}</DetailRow>
							<DetailRow name="Unpaid">{sum(invoice.unpaid)}</DetailRow>
							<Corrections id={invoice.id} />
						</>
					)
				)}
			</dl>
		</Section>
	);
}

function Corrections({ id }: { id: string }) {
	const corrections = useQuery(correctionsQuery(id)).data ?? [];
	return (
		corrections.length > 0 && (
			<DetailRow name="Corrections">
				<ul className="grid justify-items-start">
					{corrections.map((correction) => (
						<li key={correction.id}>
							<InvoiceLink invoice={correction} />
						</li>
					))}
				</ul>
			</DetailRow>
		)
	);
}
