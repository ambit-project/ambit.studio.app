import { expect, test } from "vitest";
import type { BillingChargesRow } from "#/api/generated/billing/models";
import { byClient } from "#/features/billing/charges/byClient";

const charge = (clientId: string, netPrice: number, currencyCode: string, chargedAt: string) =>
	({ clientId, clientName: "Oak", netPrice, currencyCode, chargedAt }) as BillingChargesRow;

test("two clients of the same name stay apart, and so do currencies", () => {
	const clients = byClient([
		charge("a", 100, "PLN", "2026-12-02"),
		charge("b", 1, "PLN", "2026-12-01"),
		charge("a", 10, "EUR", "2026-12-03"),
		charge("a", 50, "PLN", "2026-12-01"),
	]);
	expect(clients.map(({ id, sums }) => ({ id, sums }))).toEqual([
		{
			id: "a",
			sums: [
				{ currency: "PLN", net: 150 },
				{ currency: "EUR", net: 10 },
			],
		},
		{ id: "b", sums: [{ currency: "PLN", net: 1 }] },
	]);
	expect(clients[0]?.charges.map(({ netPrice }) => netPrice)).toEqual([50, 100, 10]);
});
