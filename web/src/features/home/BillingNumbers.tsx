import { useQuery } from "@tanstack/react-query";
import type { BillingDashboardRow } from "#/api/generated/billing/models";
import { DataState } from "#/components/data/DataState";
import { Section } from "#/components/layout/Section";
import { cents } from "#/features/billing/numbers";
import { billingDashboardQuery } from "#/features/home/homeQueries";
import { Tile } from "#/features/home/Tile";

type Count = "waitingCount" | "draftsCount" | "overdueCount";

const MONEY = [
	{ key: "waitingNet", name: "To invoice, net" },
	{ key: "overdue", name: "Overdue" },
	{ key: "receivedThisMonth", name: "Received this month" },
] as const;

/** How many of everything together, and then the money of each currency by itself. */
export function BillingNumbers() {
	const numbers = useQuery(billingDashboardQuery);
	return (
		<DataState query={numbers}>
			{(rows) => (
				<>
					<ul aria-label="Invoices" className="grid grid-cols-2 gap-3 lg:grid-cols-3">
						<Tile
							name="Charges to invoice"
							value={countOf(rows, "waitingCount")}
							to="/to-invoice"
						/>
						<Tile
							name="Drafts"
							value={countOf(rows, "draftsCount")}
							to="/invoices"
							search={{ status: "draft" }}
						/>
						<Tile
							name="Overdue invoices"
							value={countOf(rows, "overdueCount")}
							warns
							to="/invoices"
							search={{ status: "overdue", sort: "dueOn" }}
						/>
					</ul>
					{rows.length > 0 && (
						<Section title="Money">
							<ul aria-label="Money" className="grid">
								{rows.map((row) => (
									<li
										key={row.currencyCode}
										className="border-b py-2 first:pt-0 last:border-b-0 last:pb-0"
									>
										<dl className="grid gap-x-4 gap-y-1 sm:grid-cols-3">
											{MONEY.map(({ key, name }) => (
												<div key={key} className="flex justify-between gap-x-3 sm:grid">
													<dt className="text-muted-foreground">{name}</dt>
													<dd className="font-mono">
														{cents(row[key])} {row.currencyCode}
													</dd>
												</div>
											))}
										</dl>
									</li>
								))}
							</ul>
						</Section>
					)}
				</>
			)}
		</DataState>
	);
}

const countOf = (rows: BillingDashboardRow[], key: Count) =>
	rows.reduce((sum, row) => sum + (row[key] ?? 0), 0);
