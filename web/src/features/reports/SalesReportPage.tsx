import { useQuery } from "@tanstack/react-query";
import { ChevronLeft, ChevronRight } from "lucide-react";
import { DataState } from "#/components/data/DataState";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { ViewSwitch } from "#/components/lists/ViewSwitch";
import { Button } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { CURRENCIES, type ReportFilters } from "#/features/reports/reportFilters";
import { salesQuery } from "#/features/reports/reportQueries";
import { SalesCards, SalesTable } from "#/features/reports/SalesTable";

type Props = {
	filters: ReportFilters;
	/** Changes only what it gets. */
	onFilter: (change: ReportFilters) => void;
};

export function SalesReportPage({ filters, onFilter }: Props) {
	const present = new Date().getFullYear();
	const { year = present, currency = "PLN" } = filters;
	const sales = useQuery(salesQuery(year, currency));
	const seesAll = useCan("leads.all");
	const go = (to: number) => onFilter({ year: to === present ? undefined : to });
	return (
		<Page title="Sales report" description="Won leads by month." narrow>
			<div className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<div className="flex items-center gap-1">
					<Button
						variant="outline"
						size="icon"
						aria-label="Previous year"
						disabled={year <= 2000}
						focusableWhenDisabled
						onClick={() => go(year - 1)}
					>
						<ChevronLeft aria-hidden />
					</Button>
					<p role="status" className="px-2 text-lg font-semibold">
						{year}
					</p>
					<Button
						variant="outline"
						size="icon"
						aria-label="Next year"
						disabled={year >= present}
						focusableWhenDisabled
						onClick={() => go(year + 1)}
					>
						<ChevronRight aria-hidden />
					</Button>
				</div>
				<p className="text-muted-foreground">
					{seesAll ? "Leads won by everybody." : "Leads won by you."}
				</p>
				<ViewSwitch
					label="Currency"
					views={CURRENCIES.map((code) => ({ name: code, value: code }))}
					value={currency}
					onChange={(code) => onFilter({ currency: code === "PLN" ? undefined : code })}
				/>
			</div>
			<DataState
				query={sales}
				isEmpty={(months) => months.length === 0}
				empty={<p>This year has not started yet.</p>}
			>
				{(months) => (
					<Panel busy={sales.isPlaceholderData}>
						<SalesTable months={months} currency={currency} />
						<SalesCards months={months} currency={currency} />
					</Panel>
				)}
			</DataState>
		</Page>
	);
}
