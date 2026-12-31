import { Link } from "@tanstack/react-router";
import type { BillingInvoicesRow } from "#/api/generated/billing/models";
import { None } from "#/components/data/None";
import { cents } from "#/components/data/numbers";
import { DataTable } from "#/components/lists/DataTable";
import { dayText } from "#/components/moments/days";
import { InvoiceMark } from "#/features/billing/invoices/InvoiceMark";
import {
	type InvoiceFilters,
	sortChange,
	sortedBy,
} from "#/features/billing/invoices/invoiceFilters";
import { nameOf } from "#/features/billing/invoices/statuses";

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
		<DataTable
			label="Invoices"
			rows={invoices}
			nameOf={nameOf}
			addressOf={({ id }) => `/invoices/${id}`}
			columns={[
				{
					name: "Number",
					cellClass: "whitespace-nowrap",
					cell: (invoice) => <InvoiceLink invoice={invoice} />,
					text: nameOf,
				},
				{
					name: "Client",
					sort: sort("clientName"),
					cellClass: "wrap-anywhere",
					cell: ({ clientName }) => clientName,
					text: ({ clientName }) => clientName,
				},
				{
					name: "Status",
					cell: (invoice) => <InvoiceMark invoice={invoice} />,
					text: ({ status }) => status,
				},
				{
					name: "Issued",
					sort: sort("issuedOn"),
					cellClass: "whitespace-nowrap",
					cell: ({ issuedOn }) => <Day value={issuedOn} />,
					text: ({ issuedOn }) => issuedOn,
				},
				{
					name: "Due",
					sort: sort("dueOn"),
					cellClass: "whitespace-nowrap",
					cell: ({ dueOn }) => <Day value={dueOn} />,
					text: ({ dueOn }) => dueOn,
				},
				{
					name: "Net",
					className: `${WIDE} text-right`,
					cellClass: AMOUNT,
					cell: ({ net, currencyCode }) => `${cents(net)} ${currencyCode}`,
					text: ({ net, currencyCode }) => `${net} ${currencyCode}`,
				},
				{
					name: "Gross",
					className: "text-right",
					sort: sort("gross"),
					cellClass: AMOUNT,
					cell: ({ gross, currencyCode }) => `${cents(gross)} ${currencyCode}`,
					text: ({ gross, currencyCode }) => `${gross} ${currencyCode}`,
				},
				{
					name: "Unpaid",
					className: "text-right",
					sort: sort("unpaid"),
					cellClass: AMOUNT,
					cell: ({ unpaid }) => (unpaid ? cents(unpaid) : <None />),
					text: ({ unpaid }) => unpaid,
				},
			]}
		/>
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
			className="font-medium text-foreground underline-offset-4 hover:underline max-md:py-1.5"
		>
			{nameOf(invoice)}
		</Link>
	);
}

const Day = ({ value }: { value: string | null }) =>
	value ? <time dateTime={value}>{dayText(value)}</time> : <None />;
