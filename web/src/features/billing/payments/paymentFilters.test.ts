import { expect, test } from "vitest";
import { paymentFilters, sortChange, sortedBy } from "#/features/billing/payments/paymentFilters";

test("the newest payments are first, and a click turns the order around", () => {
	expect(paymentFilters.parse({ status: "lost", sort: "title", page: 0 })).toEqual({});
	expect(sortedBy({}, "receivedOn")).toBe("descending");
	expect(sortChange({}, "receivedOn")).toEqual({ sort: "receivedOn", desc: undefined });
	expect(sortChange({ sort: "amount" }, "amount")).toEqual({ sort: "amount", desc: true });
});
