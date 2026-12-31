import { expect, test } from "vitest";
import {
	isFiltered,
	orderOf,
	prospectFilters,
	sortChange,
	toParams,
} from "#/features/prospects/prospectFilters";

const ANNA = "0198c0de-0000-7000-8000-00000000000a";

test("what is wrong in the address is left out", () => {
	expect(
		prospectFilters.parse({
			search: 5,
			status: "lost",
			temperature: "warm",
			taker: "anna",
			author: 1,
			sort: "note",
			desc: false,
			page: 1,
		}),
	).toEqual({});
	const right = { search: "oak", status: "rejected", temperature: "hot", taker: ANNA, page: 2 };
	expect(prospectFilters.parse(right)).toEqual(right);
});

test("without a status only what is new or taken", () => {
	expect(toParams({})).toEqual({ isOpen: true });
	expect(toParams({ status: "all" })).toEqual({});
	expect(toParams({ status: "rejected", taker: ANNA })).toEqual({
		status: "rejected",
		takerId: ANNA,
	});
	expect(isFiltered({ status: "all" })).toBe(false);
	expect(isFiltered({ status: "new" })).toBe(true);
});

test("the newest are first, and a click turns the order around", () => {
	expect(orderOf({})).toEqual({ sort: "createdAt", desc: true });
	expect(sortChange({}, "name")).toEqual({ sort: "name" });
	expect(sortChange({ sort: "name" }, "name")).toEqual({ sort: "name", desc: true });
});
