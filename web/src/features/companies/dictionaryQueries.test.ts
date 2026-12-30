import { expect, test } from "vitest";
import { choices } from "#/features/companies/dictionaryQueries";

const ENTRIES = [
	{ code: "food", name: "Food", isActive: true },
	{ code: "coal", name: "Coal", isActive: false },
];

test("an entry out of use can only be kept", () => {
	expect(choices(ENTRIES).map(({ value }) => value)).toEqual(["food"]);
	expect(choices(ENTRIES, "coal").map(({ value }) => value)).toEqual(["food", "coal"]);
});
