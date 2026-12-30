import { ApiError } from "#/api/ApiError";

/**
 * Splits a refusal into texts for the fields of a form and the rest, which belongs above the form. An error of a field
 * that the form does not have must not disappear.
 */
export function placeErrors<Field extends string>(error: unknown, fields: readonly Field[]) {
	const errors = error instanceof ApiError ? (error.problem?.errors ?? {}) : {};
	const texts: Partial<Record<Field, string>> = {};
	for (const field of fields) {
		const text = errors[field]?.[0];
		if (text) {
			texts[field] = text;
		}
	}
	const placed = Object.keys(texts).length;
	return {
		texts,
		first: fields.find((name) => texts[name]),
		rest: placed > 0 && placed === Object.keys(errors).length ? null : error,
	};
}
