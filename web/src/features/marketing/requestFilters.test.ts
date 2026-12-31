import { expect, test } from "vitest";
import {
	orderOf,
	requestFilters,
	sortChange,
	sortedBy,
	toParams,
} from "#/features/marketing/requestFilters";

test("what is wrong in the address is left out", () => {
	expect(
		requestFilters.parse({
			search: 5,
			status: "lost",
			kind: "poster",
			mine: "yes",
			sort: "price",
			desc: false,
			page: 1,
		}),
	).toEqual({});
	const right = { search: "acme", status: "in_review", kind: "campaign", mine: "taken", page: 2 };
	expect(requestFilters.parse(right)).toEqual(right);
});

test("mine is what this person ordered or took", () => {
	expect(toParams({ mine: "ordered" }, "me")).toEqual({ orderedBy: "me" });
	expect(toParams({ mine: "taken" }, "me")).toEqual({ assigneeId: "me" });
	expect(toParams({ search: "acme" }, "me")).toEqual({ q: "acme" });
});

test("the newest are first, and a click turns the order around", () => {
	expect(orderOf({})).toEqual({ sort: "createdAt", desc: true });
	expect(sortedBy({}, "dueOn")).toBe("none");
	expect(sortChange({}, "dueOn")).toEqual({ sort: "dueOn" });
	expect(sortChange({ sort: "dueOn" }, "dueOn")).toEqual({ sort: "dueOn", desc: true });
});
