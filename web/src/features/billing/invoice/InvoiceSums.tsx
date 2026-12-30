import type { BillingInvoicesRow, BillingInvoiceVatRow } from "#/api/generated/billing/models";
import { cents } from "#/features/billing/numbers";

const HEAD = "py-1 pl-4 text-right font-normal text-muted-foreground";
const CELL = "py-1 pl-4 text-right font-mono text-xs whitespace-nowrap";

/** Net, VAT and gross for each rate. It fits on a phone, so it is a table everywhere. */
export function InvoiceSums({
	invoice,
	vat,
}: {
	invoice: BillingInvoicesRow;
	vat: BillingInvoiceVatRow[];
}) {
	return (
		<table aria-label="Sums" className="ml-auto max-sm:w-full">
			<thead>
				<tr>
					<th scope="col" className="py-1 text-left font-normal text-muted-foreground">
						VAT
					</th>
					{["Net", "VAT amount", "Gross"].map((name) => (
						<th key={name} scope="col" className={HEAD}>
							{name}
						</th>
					))}
				</tr>
			</thead>
			<tbody>
				{vat.map((row) => (
					<tr key={row.vatCode} className="border-t">
						<th scope="row" className="py-1 text-left font-normal">
							{row.vatName}
						</th>
						<td className={CELL}>{cents(row.net)}</td>
						<td className={CELL}>{cents(row.vat)}</td>
						<td className={CELL}>{cents(row.gross)}</td>
					</tr>
				))}
			</tbody>
			<tfoot className="border-t border-line font-semibold">
				<tr>
					<th scope="row" className="py-1.5 text-left">
						Total {invoice.currencyCode}
					</th>
					<td className={CELL}>{cents(invoice.net)}</td>
					<td className={CELL}>{cents(invoice.vat)}</td>
					<td className={CELL}>{cents(invoice.gross)}</td>
				</tr>
			</tfoot>
		</table>
	);
}
