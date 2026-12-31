/** A spreadsheet would run a text that begins like this as a formula. */
const FORMULA = /^[=+\-@\t\r]/;
const NUMBER = /^-?\d+(\.\d+)?$/;

function cellOf(text: string) {
	const safe = FORMULA.test(text) && !NUMBER.test(text) ? `'${text}` : text;
	return /[",\n\r]/.test(safe) ? `"${safe.replaceAll('"', '""')}"` : safe;
}

export const toCsv = (rows: string[][]) =>
	rows.map((row) => row.map(cellOf).join(",")).join("\r\n");

/** The mark at the beginning tells a spreadsheet that the letters are in UTF-8. */
export function downloadCsv(name: string, rows: string[][]) {
	const address = URL.createObjectURL(
		new Blob([`\uFEFF${toCsv(rows)}`], { type: "text/csv;charset=utf-8" }),
	);
	const link = document.createElement("a");
	link.href = address;
	link.download = `${name}.csv`;
	link.click();
	setTimeout(() => URL.revokeObjectURL(address));
}
