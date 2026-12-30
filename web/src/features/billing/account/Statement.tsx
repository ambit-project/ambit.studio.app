import { Link } from "@tanstack/react-router";
import type { BillingClientStatementRow } from "#/api/generated/billing/models";
import { None } from "#/components/data/None";
import { Table } from "#/components/data/Table";
import { dayText } from "#/components/moments/days";
import { cents } from "#/features/billing/numbers";

type Props = { rows: BillingClientStatementRow[] };

const NUMBER = "text-right font-mono text-xs whitespace-nowrap";

/** In the order of days, with the balance after each. Above zero the client has to pay. */
export function StatementTable({ rows }: Props) {
	return (
		<Table
			label="Invoices and payments"
			head={[
				"Day",
				"Document",
				{ name: "Charged", className: "text-right" },
				{ name: "Paid", className: "text-right" },
				{ name: "Balance", className: "text-right" },
			]}
		>
			{rows.map((row) => (
				<tr key={row.documentId}>
					<td className="whitespace-nowrap">{row.day && dayText(row.day)}</td>
					<td className="wrap-anywhere">
						<Document row={row} />
					</td>
					<td className={NUMBER}>{row.charged ? cents(row.charged) : <None />}</td>
					<td className={NUMBER}>{row.paid ? cents(row.paid) : <None />}</td>
					<td className={`${NUMBER} font-semibold`}>{cents(row.balance)}</td>
				</tr>
			))}
		</Table>
	);
}

export function StatementCards({ rows }: Props) {
	return (
		<ul aria-label="Invoices and payments" className="md:hidden">
			{rows.map((row) => (
				<li key={row.documentId} className="grid gap-0.5 border-b py-2.5 last:border-b-0">
					<span className="flex flex-wrap items-baseline justify-between gap-x-3">
						<Document row={row} />
						<span className="font-mono text-xs">
							{cents(row.kind === "payment" ? -(row.paid ?? 0) : row.charged)}
						</span>
					</span>
					<span className="flex flex-wrap items-baseline justify-between gap-x-3 text-muted-foreground">
						<span>{row.day && dayText(row.day)}</span>
						<span>
							Balance <span className="font-mono text-xs">{cents(row.balance)}</span>
						</span>
					</span>
				</li>
			))}
		</ul>
	);
}

function Document({ row }: { row: BillingClientStatementRow }) {
	return row.kind === "payment" ? (
		<span>
			Payment{row.name && <span className="text-muted-foreground wrap-anywhere"> {row.name}</span>}
		</span>
	) : (
		<Link
			to="/invoices/$invoiceId"
			params={{ invoiceId: row.documentId ?? "" }}
			className="font-semibold text-primary underline-offset-4 hover:underline max-md:py-1.5"
		>
			{row.name}
		</Link>
	);
}
