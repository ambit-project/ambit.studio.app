import { expect, test } from "vitest";
import { offerFilters, sortChange, sortedBy } from "#/features/offers/offerFilters";

test("what is wrong in the address is left out", () => {
	expect(offerFilters.parse({ status: "paid", sort: "id", page: 1 })).toEqual({});
	expect(offerFilters.parse({ status: "expired", page: 2 })).toEqual({
		status: "expired",
		page: 2,
	});
});

test("the newest are first, and a click turns the order around", () => {
	expect(sortedBy({}, "createdAt")).toBe("descending");
	expect(sortChange({ sort: "net" }, "net")).toEqual({ sort: "net", desc: true });
});
