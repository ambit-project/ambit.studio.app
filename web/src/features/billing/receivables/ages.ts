import type { BillingReceivablesRow } from "#/api/generated/billing/models";

/** How long after the day of payment, as in billing_app.receivables. */
export const AGES = [
	{ key: "notDue", name: "Not due yet" },
	{ key: "days30", name: "1–30 days" },
	{ key: "days60", name: "31–60" },
	{ key: "days90", name: "61–90" },
	{ key: "older", name: "Over 90" },
] as const;

export type Sum = (typeof AGES)[number]["key"] | "total" | "overpaid";

export const sumOf = (rows: BillingReceivablesRow[], key: Sum) =>
	rows.reduce((sum, row) => sum + (row[key] ?? 0), 0);

export const overdueOf = ({ total, notDue }: BillingReceivablesRow) => (total ?? 0) - (notDue ?? 0);

/** Currencies are never added together, so each has a table of its own. */
export function byCurrency(rows: BillingReceivablesRow[]) {
	const currencies = new Set(rows.map(({ currencyCode }) => currencyCode ?? ""));
	return [...currencies].map((currency) => ({
		currency,
		items: rows.filter(({ currencyCode }) => currencyCode === currency),
	}));
}
