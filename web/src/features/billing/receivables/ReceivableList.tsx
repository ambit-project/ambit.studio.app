import type { BillingReceivablesRow } from "#/api/generated/billing/models";
import { None } from "#/components/data/None";
import { Table } from "#/components/data/Table";
import { AccountLink } from "#/features/billing/account/AccountLink";
import { cents } from "#/features/billing/numbers";
import { AGES, sumOf } from "#/features/billing/receivables/ages";

type Props = { rows: BillingReceivablesRow[]; currency: string };

const NUMBER = "text-right font-mono text-xs whitespace-nowrap";

const keyOf = ({ clientId, currencyCode }: BillingReceivablesRow) => `${clientId} ${currencyCode}`;

export function ReceivableTable({ rows, currency }: Props) {
	return (
		<Table
			label={`Receivables in ${currency}`}
			head={[
				"Client",
				...AGES.map(({ name }) => ({ name, className: "text-right" })),
				{ name: "Total", className: "text-right" },
				{ name: "Overpaid", className: "text-right" },
			]}
			foot={
				<tr>
					<th scope="row" className="h-9 px-3 text-left">
						Total
					</th>
					{AGES.map(({ key }) => (
						<td key={key} className={NUMBER}>
							{cents(sumOf(rows, key))}
						</td>
					))}
					<td className={NUMBER}>{cents(sumOf(rows, "total"))}</td>
					<td className={NUMBER}>{cents(sumOf(rows, "overpaid"))}</td>
				</tr>
			}
		>
			{rows.map((row) => (
				<tr key={keyOf(row)}>
					<td className="wrap-anywhere">
						<AccountLink {...row} />
					</td>
					{AGES.map(({ key }) => (
						<td key={key} className={NUMBER}>
							{row[key] ? cents(row[key]) : <None />}
						</td>
					))}
					<td className={`${NUMBER} font-semibold`}>{row.total ? cents(row.total) : <None />}</td>
					<td className={NUMBER}>{row.overpaid ? cents(row.overpaid) : <None />}</td>
				</tr>
			))}
		</Table>
	);
}

/** Only what a client has, because five columns do not fit on a phone. */
export function ReceivableCards({ rows, currency }: Props) {
	return (
		<ul aria-label={`Receivables in ${currency}`} className="md:hidden">
			{rows.map((row) => (
				<li key={keyOf(row)} className="grid gap-0.5 border-b py-2.5">
					<AccountLink {...row} />
					<dl className="grid gap-0.5">
						{AGES.map(
							({ key, name }) => row[key] !== 0 && <Sum key={key} name={name} value={row[key]} />,
						)}
						{row.total !== 0 && <Sum name="Total" value={row.total} strong />}
						{row.overpaid !== 0 && <Sum name="Overpaid" value={row.overpaid} />}
					</dl>
				</li>
			))}
			<li className="pt-2.5">
				<dl>
					<Sum name="Total of all" value={sumOf(rows, "total")} strong />
				</dl>
			</li>
		</ul>
	);
}

function Sum({ name, value, strong }: { name: string; value: number | null; strong?: boolean }) {
	return (
		<div className={`flex justify-between gap-x-3 ${strong ? "font-semibold" : ""}`}>
			<dt className={strong ? "" : "text-muted-foreground"}>{name}</dt>
			<dd className="font-mono text-xs leading-5">{cents(value)}</dd>
		</div>
	);
}
