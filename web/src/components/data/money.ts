/** Whole amounts without cents, and others always with two digits. */
export function money(value: number, currency: string) {
	const digits = Number.isInteger(value) ? 0 : 2;
	const amount = value.toLocaleString("en-GB", {
		minimumFractionDigits: digits,
		maximumFractionDigits: digits,
	});
	return `${amount} ${currency}`;
}

/** What a person has typed, with spaces between thousands and a comma or a dot. Nothing when it is not a number. */
export function toAmount(text: string) {
	const plain = text.replace(/\s/g, "").replace(",", ".");
	return /^-?\d+(\.\d+)?$/.test(plain) ? Number(plain) : null;
}
