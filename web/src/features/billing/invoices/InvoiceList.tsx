import { Link } from "@tanstack/react-router";
import type { BillingInvoicesRow } from "#/api/generated/billing/models";
import { None } from "#/components/data/None";
import { Table } from "#/components/data/Table";
import { dayText } from "#/components/moments/days";
import { InvoiceMark } from "#/features/billing/invoices/InvoiceMark";
import {
	type InvoiceFilters,
	sortChange,
	sortedBy,
} from "#/features/billing/invoices/invoiceFilters";
import { nameOf } from "#/features/billing/invoices/statuses";
import { cents } from "#/features/billing/numbers";

type Props = { invoices: BillingInvoicesRow[] };

type TableProps = Props & { filters: InvoiceFilters; onSort: (change: InvoiceFilters) => void };

/** Columns that are only on a wide screen. */
const WIDE = "max-xl:hidden";
const AMOUNT = "text-right font-mono text-xs whitespace-nowrap";

export function InvoiceTable({ invoices, filters, onSort }: TableProps) {
	const sort = (column: Parameters<typeof sortedBy>[1]) => ({
		sorted: sortedBy(filters, column),
		onSort: () => onSort(sortChange(filters, column)),
	});
	return (
		<Table
			label="Invoices"
			head={[
				"Number",
				{ name: "Client", sort: sort("clientName") },
				"Status",
				{ name: "Issued", sort: sort("issuedOn") },
				{ name: "Due", sort: sort("dueOn") },
				{ name: "Net", className: `${WIDE} text-right` },
				{ name: "Gross", className: "text-right", sort: sort("gross") },
				{ name: "Unpaid", className: "text-right", sort: sort("unpaid") },
			]}
		>
			{invoices.map((invoice) => (
				<tr key={invoice.id}>
					<td className="whitespace-nowrap">
						<InvoiceLink invoice={invoice} />
					</td>
					<td className="wrap-anywhere">{invoice.clientName}</td>
					<td>
						<InvoiceMark invoice={invoice} />
					</td>
					<td className="whitespace-nowrap">
						<Day value={invoice.issuedOn} />
					</td>
					<td className="whitespace-nowrap">
						<Day value={invoice.dueOn} />
					</td>
					<td className={`${WIDE} ${AMOUNT}`}>
						{cents(invoice.net)} {invoice.currencyCode}
					</td>
					<td className={AMOUNT}>
						{cents(invoice.gross)} {invoice.currencyCode}
					</td>
					<td className={AMOUNT}>{invoice.unpaid ? cents(invoice.unpaid) : <None />}</td>
				</tr>
			))}
		</Table>
	);
}

export function InvoiceCards({ invoices }: Props) {
	return (
		<ul aria-label="Invoices" className="md:hidden">
			{invoices.map((invoice) => (
				<li key={invoice.id} className="grid gap-0.5 border-b py-2.5 last:border-b-0">
					<span className="flex flex-wrap items-center justify-between gap-x-3">
						<InvoiceLink invoice={invoice} />
						<InvoiceMark invoice={invoice} />
					</span>
					<span className="wrap-anywhere">{invoice.clientName}</span>
					<span className="flex flex-wrap justify-between gap-x-3">
						<span className="text-muted-foreground">
							{invoice.dueOn && `Due ${dayText(invoice.dueOn)}`}
						</span>
						<span className="font-mono text-xs leading-5">
							{cents(invoice.gross)} {invoice.currencyCode}
						</span>
					</span>
				</li>
			))}
		</ul>
	);
}

export function InvoiceLink({
	invoice,
}: {
	invoice: Pick<BillingInvoicesRow, "id" | "number" | "kind">;
}) {
	return (
		<Link
			to="/invoices/$invoiceId"
			params={{ invoiceId: invoice.id }}
			className="font-semibold text-primary underline-offset-4 hover:underline max-md:py-1.5"
		>
			{nameOf(invoice)}
		</Link>
	);
}

const Day = ({ value }: { value: string | null }) =>
	value ? <time dateTime={value}>{dayText(value)}</time> : <None />;
