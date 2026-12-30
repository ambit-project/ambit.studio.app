import { expect, test } from "vitest";
import { allPages } from "#/api/allPages";

test("reads until there is no next page", async () => {
	const pages = {
		first: { items: [1, 2], next: "b" },
		b: { items: [3], next: "c" },
		c: { items: [], next: null },
	};
	const asked: (string | undefined)[] = [];

	const all = await allPages((after) => {
		asked.push(after);
		return Promise.resolve(pages[(after ?? "first") as keyof typeof pages]);
	});

	expect(all).toEqual([1, 2, 3]);
	expect(asked).toEqual([undefined, "b", "c"]);
});
