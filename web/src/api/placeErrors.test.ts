import { expect, test } from "vitest";
import { ApiError, errorText } from "#/api/ApiError";
import { placeErrors } from "#/api/placeErrors";

const refusal = (errors?: Record<string, string[]>) =>
	new ApiError(409, { detail: "This login is already taken.", errors });

test("an error of a field goes to the field", () => {
	const placed = placeErrors(refusal({ login: ["Taken."] }), ["name", "login"]);
	expect(placed).toEqual({ texts: { login: "Taken." }, first: "login", rest: null });
});

test("an error of a field that the form does not have stays above the form", () => {
	const error = refusal({ login: ["Taken."], other: ["Wrong."] });
	expect(placeErrors(error, ["login"]).rest).toBe(error);
});

test("a refusal without fields stays above the form", () => {
	const error = refusal();
	expect(placeErrors(error, ["login"])).toEqual({ texts: {}, first: undefined, rest: error });
});

test("a failure does not show its cause", () => {
	expect(errorText(new ApiError(500, null))).toBe("Something went wrong. Try again in a moment.");
	expect(errorText(new TypeError("Failed to fetch"))).toContain("no connection");
});
