import { Link } from "@tanstack/react-router";
import { amount, money } from "#/components/data/money";
import { monthName } from "#/components/data/months";
import { Table } from "#/components/data/Table";
import { Change, Percent } from "#/features/reports/Change";
import type { SalesMonth } from "#/features/reports/reportQueries";

type Currency = "PLN" | "EUR" | "USD";

type Props = { months: SalesMonth[]; currency: Currency };

const NUMBER = "text-right font-mono text-xs whitespace-nowrap";

const RIGHT = "text-right whitespace-nowrap";

/** Columns that are only on a wide screen. */
const WIDE = "max-xl:hidden";

export function SalesTable({ months, currency }: Props) {
	const highest = Math.max(...months.map(({ wonValue }) => wonValue));
	return (
		<Table
			label="Sales by month"
			head={[
				"Month",
				{ name: "Won leads", className: RIGHT },
				{ name: `Net value, ${currency}`, className: `${RIGHT} w-1/3` },
				{ name: "Change", className: RIGHT },
				{ name: "Change, %", className: RIGHT },
				{ name: "Year to date", className: RIGHT },
				{ name: "3-month avg.", className: `${RIGHT} ${WIDE}` },
			]}
			foot={
				<tr>
					<th scope="row" className="h-9 px-3 text-left">
						Total
					</th>
					<td className={NUMBER}>{countOf(months)}</td>
					<td className={NUMBER}>{amount(totalOf(months))}</td>
					<td colSpan={3} />
					<td className={WIDE} />
				</tr>
			}
		>
			{months.map((month) => (
				<tr key={month.month}>
					<td className="whitespace-nowrap">
						<MonthLink month={month} currency={currency} />
					</td>
					<td className={NUMBER}>{month.wonCount}</td>
					<td className={NUMBER}>
						<span className="flex items-center gap-3">
							<Bar value={month.wonValue} highest={highest} />
							<span className="min-w-24">{amount(month.wonValue)}</span>
						</span>
					</td>
					<td className={RIGHT}>
						<Change month={month} />
					</td>
					<td className={RIGHT}>
						<Percent value={month.changePercent} />
					</td>
					<td className={NUMBER}>{amount(month.yearToDate)}</td>
					<td className={`${NUMBER} ${WIDE}`}>{amount(month.average3Months)}</td>
				</tr>
			))}
		</Table>
	);
}

export function SalesCards({ months, currency }: Props) {
	const highest = Math.max(...months.map(({ wonValue }) => wonValue));
	return (
		<ul aria-label="Sales by month" className="md:hidden">
			{months.map((month) => (
				<li key={month.month} className="grid gap-1 border-b py-2.5">
					<span className="flex flex-wrap items-baseline justify-between gap-x-3">
						<MonthLink month={month} currency={currency} />
						<span className="font-mono text-xs">{money(month.wonValue, currency)}</span>
					</span>
					<span className="flex">
						<Bar value={month.wonValue} highest={highest} />
					</span>
					<span className="flex flex-wrap items-center justify-between gap-x-3 text-muted-foreground">
						<span>Won leads: {month.wonCount}</span>
						<span className="flex items-center gap-2 text-foreground">
							<Change month={month} />
							<Percent value={month.changePercent} />
						</span>
					</span>
				</li>
			))}
			<li className="flex flex-wrap justify-between gap-x-3 pt-2.5 font-semibold">
				<span>Total, won leads: {countOf(months)}</span>
				<span className="font-mono text-xs leading-5">{money(totalOf(months), currency)}</span>
			</li>
		</ul>
	);
}

/** The number is next to it, so it is only for the eyes. */
function Bar({ value, highest }: { value: number; highest: number }) {
	return (
		<span className="h-3 min-w-0 flex-1" aria-hidden>
			<span
				className="block h-full rounded-r-sm bg-primary"
				style={{ width: highest > 0 ? `${(value / highest) * 100}%` : 0 }}
			/>
		</span>
	);
}

function MonthLink({
	month: { month, isFinished },
	currency,
}: {
	month: SalesMonth;
	currency: Currency;
}) {
	const closed = month.slice(0, 7);
	return (
		<span>
			<Link
				to="/leads"
				search={{ view: "list", stage: "won", closed, currency }}
				className="font-semibold text-primary underline-offset-4 hover:underline max-md:py-1.5"
			>
				{monthName(closed)}
			</Link>
			{!isFinished && <span className="text-muted-foreground"> so far</span>}
		</span>
	);
}

const countOf = (months: SalesMonth[]) => months.reduce((sum, { wonCount }) => sum + wonCount, 0);

/** The database has added it up already. */
const totalOf = (months: SalesMonth[]) => months.at(-1)?.yearToDate ?? 0;
