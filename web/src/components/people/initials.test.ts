import { expect, test } from "vitest";
import { initialsOf } from "#/components/people/initials";

test.each([
	["Anna Nowak", "AN"],
	["  anna maria   nowak ", "AN"],
	["Łucja", "Ł"],
	["𝒜da Żak", "𝒜Ż"],
	["", ""],
])("initials of %j", (name, initials) => {
	expect(initialsOf(name)).toBe(initials);
});
