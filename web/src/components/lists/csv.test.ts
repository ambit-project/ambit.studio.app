import { expect, test } from "vitest";
import { toCsv } from "#/components/lists/csv";

test("a text with a comma, a quote or a new line is in quotes", () => {
	expect(toCsv([["Acme, Inc.", 'The "best"', "a\nb", "plain"]])).toBe(
		'"Acme, Inc.","The ""best""","a\nb",plain',
	);
});

test("a text is never a formula, and a number stays a number", () => {
	expect(toCsv([["=1+1", "@SUM(A1)", "+48 22 555", "-12.50"]])).toBe(
		"'=1+1,'@SUM(A1),'+48 22 555,-12.50",
	);
});

test("rows are lines", () => {
	expect(toCsv([["Name"], ["Acme"]])).toBe("Name\r\nAcme");
});
