import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { cn } from "cn";
import { useState } from "react";
import { DataState } from "#/components/data/DataState";
import { money } from "#/components/data/money";
import { monthName } from "#/components/data/months";
import { Section } from "#/components/layout/Section";
import { ViewSwitch } from "#/components/lists/ViewSwitch";
import { Tooltip } from "#/components/ui/tooltip";
import { short, topOf } from "#/features/reports/chartScale";
import { CURRENCIES } from "#/features/reports/reportFilters";
import { type SalesMonth, salesQuery } from "#/features/reports/reportQueries";

type Currency = (typeof CURRENCIES)[number];

/** Won sales of this year, for the home page. The report has the same numbers in a table. */
export function SalesChart() {
	const year = new Date().getFullYear();
	const [currency, setCurrency] = useState<Currency>("PLN");
	const sales = useQuery(salesQuery(year, currency));
	return (
		<Section
			title={`Won sales in ${year}`}
			action={
				<ViewSwitch
					label="Currency"
					views={CURRENCIES.map((code) => ({ name: code, value: code }))}
					value={currency}
					onChange={setCurrency}
				/>
			}
		>
			<DataState query={sales}>
				{(months) => (
					<div aria-busy={sales.isPlaceholderData} className="grid gap-5 aria-busy:opacity-60">
						<p className="flex flex-wrap items-baseline justify-between gap-x-4">
							<span className="text-2xl font-semibold tracking-tight tabular-nums">
								{money(months.at(-1)?.yearToDate ?? 0, currency)}
							</span>
							<Link
								to="/sales-report"
								search={currency === "PLN" ? {} : { currency }}
								className="text-muted-foreground underline-offset-4 hover:text-foreground hover:underline"
							>
								Sales report
							</Link>
						</p>
						<Bars months={months} currency={currency} year={year} />
					</div>
				)}
			</DataState>
		</Section>
	);
}

type BarsProps = { months: SalesMonth[]; currency: Currency; year: number };

/** Each month leads to its leads. One that still lasts is amber, because it will grow. */
function Bars({ months, currency, year }: BarsProps) {
	const top = topOf(Math.max(0, ...months.map(({ wonValue }) => wonValue)));
	const all = Array.from({ length: 12 }, (_, index) => {
		const key = `${year}-${String(index + 1).padStart(2, "0")}`;
		return { key, month: months.find(({ month }) => month.startsWith(key)) };
	});
	return (
		<div className="grid grid-cols-[auto_1fr] gap-x-3">
			<div
				className="flex h-44 flex-col justify-between text-right font-mono text-[0.6875rem] leading-none text-muted-foreground"
				aria-hidden
			>
				<span className="-translate-y-1/2">{short(top)}</span>
				<span>{short(top / 2)}</span>
				<span className="translate-y-1/2">0</span>
			</div>
			<div className="relative h-44">
				<div className="absolute inset-0 flex flex-col justify-between" aria-hidden>
					<span className="border-t" />
					<span className="border-t" />
					<span className="border-t border-line" />
				</div>
				<ul aria-label="Won sales by month" className="absolute inset-0 grid grid-cols-12">
					{all.map(({ key, month }) => (
						<li key={key} className="h-full">
							{month && (
								<Tooltip
									side="top"
									text={
										<>
											<span className="block font-medium">
												{monthName(key)}
												{!month.isFinished && " so far"}
											</span>
											{money(month.wonValue, currency)}, {leads(month.wonCount)}
										</>
									}
								>
									<Link
										to="/leads"
										search={{ view: "list", stage: "won", closed: key, currency }}
										aria-label={`${monthName(key)}: ${money(month.wonValue, currency)}, ${leads(month.wonCount)}`}
										className="group flex h-full items-end justify-center px-[12%] outline-offset-0 hover:bg-accent"
									>
										<span
											className={cn(
												"w-full max-w-9 rounded-t-sm transition-[height] duration-200",
												month.isFinished ? "bg-chart" : "bg-brand",
												month.wonValue > 0 && "min-h-0.5",
											)}
											style={{ height: `${(month.wonValue / top) * 100}%` }}
										/>
									</Link>
								</Tooltip>
							)}
						</li>
					))}
				</ul>
			</div>
			<span />
			<div
				className="mt-2 grid grid-cols-12 text-center text-[0.6875rem] text-muted-foreground"
				aria-hidden
			>
				{all.map(({ key }) => (
					<span key={key}>
						<span className="sm:hidden">{monthName(key).slice(0, 1)}</span>
						<span className="max-sm:hidden">{monthName(key).slice(0, 3)}</span>
					</span>
				))}
			</div>
		</div>
	);
}

const leads = (count: number) => (count === 1 ? "1 lead" : `${count} leads`);
