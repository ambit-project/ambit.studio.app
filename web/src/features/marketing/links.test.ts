import { expect, test } from "vitest";
import { splitLinks } from "#/features/marketing/links";

const linksOf = (text: string) =>
	splitLinks(text)
		.filter(({ link }) => link)
		.map(({ text }) => text);

test("only http and https become links", () => {
	expect(linksOf("See https://example.com/a?b=1&c=2 and HTTP://example.com.")).toEqual([
		"https://example.com/a?b=1&c=2",
		"HTTP://example.com",
	]);
	expect(linksOf("javascript:alert(1) data:text/html,x ftp://example.com www.example.com")).toEqual(
		[],
	);
	expect(linksOf("https:// http://[")).toEqual([]);
});

test("a full stop or a bracket after an address stays in the text", () => {
	expect(linksOf("(https://example.com/post), https://example.com!")).toEqual([
		"https://example.com/post",
		"https://example.com",
	]);
});

test("no letter of the text is lost", () => {
	for (const text of ["", "One\n\ntwo", "a https://example.com/x.\nb http://example.com"]) {
		expect(
			splitLinks(text)
				.map((part) => part.text)
				.join(""),
		).toBe(text);
	}
});
