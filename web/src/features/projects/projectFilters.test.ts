import { expect, test } from "vitest";
import { projectFilters, sortChange, sortedBy } from "#/features/projects/projectFilters";

test("what is wrong in the address is left out", () => {
	expect(
		projectFilters.parse({ status: "lost", manager: "tomek", sort: "price", page: 1 }),
	).toEqual({});
	expect(projectFilters.parse({ status: "on_hold", page: 2 })).toEqual({
		status: "on_hold",
		page: 2,
	});
});

test("the newest are first, and a click turns the order around", () => {
	expect(sortedBy({}, "createdAt")).toBe("descending");
	expect(sortChange({}, "createdAt")).toEqual({ sort: "createdAt", desc: undefined });
	expect(sortChange({ sort: "name" }, "name")).toEqual({ sort: "name", desc: true });
	expect(sortChange({ sort: "name", desc: true }, "endsOn")).toEqual({
		sort: "endsOn",
		desc: undefined,
	});
});
