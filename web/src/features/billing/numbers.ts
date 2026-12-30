const format = (value: number, from: number, to: number) =>
	value.toLocaleString("en-GB", { minimumFractionDigits: from, maximumFractionDigits: to });

/** On an invoice every amount has cents, so the columns are even. */
export const cents = (value: number | null) => format(value ?? 0, 2, 2);

/** A price may be less than a cent, e.g. of one message. */
export const unitPrice = (value: number) => format(value, 2, 4);

export const quantity = (value: number) => format(value, 0, 3);
