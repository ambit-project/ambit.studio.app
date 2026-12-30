import { expect, test } from "vitest";
import { companyFilters, sortChange, sortedBy } from "#/features/companies/companyFilters";

test("a damaged address opens the list without what is wrong", () => {
	expect(
		companyFilters.parse({ search: "wood", sort: "password", desc: "yes", page: -1, country: 7 }),
	).toEqual({ search: "wood" });
});

test("the list is by name at first, and a click turns the order around", () => {
	expect(sortedBy({}, "name")).toBe("ascending");
	expect(sortChange({}, "name")).toEqual({ sort: undefined, desc: true });
	expect(sortChange({ desc: true }, "name")).toEqual({ sort: undefined, desc: undefined });
});

test("another column starts from the beginning", () => {
	expect(sortedBy({}, "clientSince")).toBe("none");
	expect(sortChange({ desc: true }, "clientSince")).toEqual({
		sort: "clientSince",
		desc: undefined,
	});
});
