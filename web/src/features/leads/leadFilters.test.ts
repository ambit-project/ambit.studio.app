import { expect, test } from "vitest";
import { leadFilters, orderOf, sortChange, sortedBy } from "#/features/leads/leadFilters";

test("a damaged address opens the board without what is wrong", () => {
	expect(
		leadFilters.parse({
			view: "map",
			owner: "me",
			stage: "sold",
			closed: "2026-13",
			sort: "secret",
			search: "wood",
		}),
	).toEqual({ search: "wood" });
});

test("the newest leads are first until a column is chosen", () => {
	expect(orderOf({})).toEqual({ sort: "createdAt", desc: true });
	expect(sortedBy({}, "createdAt")).toBe("descending");
	expect(sortedBy(sortChange({}, "createdAt"), "createdAt")).toBe("ascending");
	expect(sortedBy(sortChange({}, "title"), "title")).toBe("ascending");
	expect(sortedBy(sortChange({ sort: "title" }, "title"), "title")).toBe("descending");
});
