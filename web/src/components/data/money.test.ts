import { expect, test } from "vitest";
import { money, toAmount } from "#/components/data/money";

test("cents are shown only when there are any", () => {
	expect(money(12000, "PLN")).toBe("12,000 PLN");
	expect(money(12000.5, "EUR")).toBe("12,000.50 EUR");
});

test.each([
	["12 000,50", 12000.5],
	["12\u00a0000", 12000],
	["0.99", 0.99],
	["-5", -5],
])("%j is an amount", (text, amount) => {
	expect(toAmount(text)).toBe(amount);
});

// A comma for thousands would make a hundred times less out of it, so it is refused.
test.each(["", " ", "abc", "1,000.50", "1e5", "5 PLN"])("%j is not an amount", (text) => {
	expect(toAmount(text)).toBeNull();
});
