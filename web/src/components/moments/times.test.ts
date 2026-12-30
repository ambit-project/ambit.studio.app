import { expect, test } from "vitest";
import { MINUTES, readTime } from "#/components/moments/times";

test.each([
	["9", "09:00"],
	["14", "14:00"],
	["9:05", "09:05"],
	["9.30", "09:30"],
	["905", "09:05"],
	[" 2359 ", "23:59"],
])("%j is %s", (typed, time) => {
	expect(readTime(typed)).toBe(time);
});

test.each(["", "24:00", "9:60", "9:5", "nine", "-1", "12345"])("%j is not a time", (typed) => {
	expect(readTime(typed)).toBeUndefined();
});

test("minutes to choose are ten apart", () => {
	expect(MINUTES).toEqual(["00", "10", "20", "30", "40", "50"]);
});
