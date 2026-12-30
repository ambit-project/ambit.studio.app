import { useQuery } from "@tanstack/react-query";
import type { ReactNode } from "react";
import type { BillingInvoiceLinesRow, BillingInvoicesRow } from "#/api/generated/billing/models";
import { Table } from "#/components/data/Table";
import { vatRatesQuery } from "#/features/billing/invoice/oneInvoiceQueries";
import { isCorrection } from "#/features/billing/invoices/statuses";
import { cents, quantity, unitPrice } from "#/features/billing/numbers";

type Props = {
	invoice: BillingInvoicesRow;
	lines: BillingInvoiceLinesRow[];
	/** Only of a draft, and nothing for somebody who may only look. */
	actions: ((line: BillingInvoiceLinesRow) => ReactNode) | undefined;
};

const NUMBER = "text-right font-mono text-xs whitespace-nowrap";

/** In a correction the quantity and the price are the right ones, and the last column says how much changes. */
export function InvoiceLines({ invoice, lines, actions }: Props) {
	const rates = useQuery(vatRatesQuery).data;
	const vat = (code: string) => rates?.find((rate) => rate.code === code)?.name ?? code;
	const sum = isCorrection(invoice) ? "Net difference" : "Net";
	return (
		<div>
			<Table
				label="Lines"
				head={[
					{ name: "No.", className: "w-12" },
					"Description",
					{ name: "Quantity", className: "text-right" },
					{ name: "Net price", className: "text-right" },
					"VAT",
					{ name: sum, className: "text-right" },
					...(actions ? [{ name: "Actions", className: "w-20 print:hidden" }] : []),
				]}
			>
				{lines.map((line, index) => (
					<tr key={line.id}>
						<td className="font-mono text-xs">{index + 1}</td>
						<td className="wrap-anywhere">{line.description}</td>
						<td className={NUMBER}>{quantity(line.quantity)}</td>
						<td className={NUMBER}>{unitPrice(line.unitPrice)}</td>
						<td>{vat(line.vatCode)}</td>
						<td className={NUMBER}>{cents(line.net)}</td>
						{actions && <td className="print:hidden">{actions(line)}</td>}
					</tr>
				))}
			</Table>
			<ul aria-label="Lines" className="md:hidden print:hidden">
				{lines.map((line) => (
					<li key={line.id} className="flex items-start gap-2 border-b py-2.5 last:border-b-0">
						<div className="grid min-w-0 flex-1 gap-0.5">
							<span className="font-semibold wrap-anywhere">{line.description}</span>
							<span className="font-mono text-xs">
								{quantity(line.quantity)} × {unitPrice(line.unitPrice)}
							</span>
							<span className="flex flex-wrap justify-between gap-x-3">
								<span className="text-muted-foreground">VAT {vat(line.vatCode)}</span>
								<span className="font-mono text-xs leading-5">
									{sum} {cents(line.net)}
								</span>
							</span>
						</div>
						{actions?.(line)}
					</li>
				))}
			</ul>
		</div>
	);
}
