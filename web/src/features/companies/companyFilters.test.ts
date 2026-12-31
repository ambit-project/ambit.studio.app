import { expect, test } from "vitest";
import {
	companyFilters,
	isFiltered,
	sortChange,
	sortedBy,
	toParams,
} from "#/features/companies/companyFilters";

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

test("the responsible person is me, nobody or somebody by their id", () => {
	const anna = "0193c0de-0000-7000-8000-000000000001";
	const piotr = "0193c0de-0000-7000-8000-000000000002";
	const asked = (responsible: unknown) => {
		const { responsibleId, hasResponsible } = toParams(companyFilters.parse({ responsible }), anna);
		return [responsibleId, hasResponsible];
	};
	expect(asked("me")).toEqual([anna, undefined]);
	expect(asked("none")).toEqual([undefined, false]);
	expect(asked(piotr)).toEqual([piotr, undefined]);
	expect(asked("Piotr")).toEqual([undefined, undefined]);
	expect(asked(7)).toEqual([undefined, undefined]);
	expect(isFiltered({ responsible: "none" })).toBe(true);
	expect(isFiltered({})).toBe(false);
});
