import { expect, test } from "vitest";
import { cents, quantity, unitPrice } from "#/features/billing/numbers";

test("amounts of an invoice are written with all that matters", () => {
	expect([cents(1200), cents(-20.5), cents(null)]).toEqual(["1,200.00", "-20.50", "0.00"]);
	expect([unitPrice(90), unitPrice(0.0125)]).toEqual(["90.00", "0.0125"]);
	expect([quantity(1), quantity(2.125)]).toEqual(["1", "2.125"]);
});
