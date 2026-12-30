export const money = (value: number, currency: string) => `${amount(value)} ${currency}`;

/** Whole amounts without cents, and others always with two digits. For a table that names its currency elsewhere. */
export function amount(value: number) {
	const digits = Number.isInteger(value) ? 0 : 2;
	return value.toLocaleString("en-GB", {
		minimumFractionDigits: digits,
		maximumFractionDigits: digits,
	});
}

/** What a person has typed, with spaces between thousands and a comma or a dot. Nothing when it is not a number. */
export function toAmount(text: string) {
	const plain = text.replace(/\s/g, "").replace(",", ".");
	return /^-?\d+(\.\d+)?$/.test(plain) ? Number(plain) : null;
}
