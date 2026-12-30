import { expect, test } from "vitest";
import type { BillingReceivablesRow } from "#/api/generated/billing/models";
import { byCurrency, overdueOf, sumOf } from "#/features/billing/receivables/ages";

const row = (currencyCode: string, notDue: number, older: number) =>
	({ currencyCode, notDue, older, total: notDue + older }) as BillingReceivablesRow;

test("each currency is added up by itself", () => {
	const groups = byCurrency([row("PLN", 10, 5), row("EUR", 0, 7), row("PLN", 1, 0)]);
	expect(groups.map(({ currency, items }) => [currency, sumOf(items, "total")])).toEqual([
		["PLN", 16],
		["EUR", 7],
	]);
	expect(overdueOf(row("PLN", 10, 5))).toBe(5);
	// What the API leaves out is nothing.
	expect(sumOf([row("PLN", 10, 5)], "overpaid")).toBe(0);
});
