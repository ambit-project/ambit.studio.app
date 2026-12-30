import { expect, test } from "vitest";
import { invoiceFilters, sortChange, sortedBy } from "#/features/billing/invoices/invoiceFilters";

test("what is wrong in the address is left out", () => {
	expect(invoiceFilters.parse({ status: "paid", kind: "bill", sort: "id", page: 1 })).toEqual({});
	expect(invoiceFilters.parse({ status: "overdue", page: 2 })).toEqual({
		status: "overdue",
		page: 2,
	});
});

test("the newest are first, and a click turns the order around", () => {
	expect(sortedBy({}, "createdAt")).toBe("descending");
	expect(sortChange({ sort: "dueOn" }, "dueOn")).toEqual({ sort: "dueOn", desc: true });
	expect(sortChange({ sort: "dueOn", desc: true }, "gross")).toEqual({
		sort: "gross",
		desc: undefined,
	});
});
