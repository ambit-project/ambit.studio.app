import { expect, test } from "vitest";
import { sums } from "#/features/leads/board/sums";

const lead = (estimatedValue: number, currencyCode: string) => ({ estimatedValue, currencyCode });

test("currencies are never added to each other", () => {
	expect(sums([lead(0.1, "PLN"), lead(5, "EUR"), lead(0.2, "PLN")])).toEqual(["5 EUR", "0.30 PLN"]);
	expect(sums([])).toEqual([]);
});
