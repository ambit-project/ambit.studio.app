/** A month is a text like 2026-12, as in an address. */
const NAME = new Intl.DateTimeFormat("en-GB", { month: "long", timeZone: "UTC" });

export const monthName = (month: string) => NAME.format(new Date(`${month}-01T00:00:00Z`));

export const monthAndYear = (month: string) => `${monthName(month)} ${month.slice(0, 4)}`;

const OFFSET = new Intl.DateTimeFormat("en-GB", {
	timeZone: "Europe/Warsaw",
	timeZoneName: "longOffset",
});

/** Midnight in Poland, because the reports of the database count months there. The clocks never change on the first day. */
function startOf(month: string) {
	const utc = new Date(`${month}-01T00:00:00Z`);
	const zone = OFFSET.formatToParts(utc).find(({ type }) => type === "timeZoneName")?.value;
	return new Date(`${month}-01T00:00:00${zone?.replace("GMT", "")}`).toISOString();
}

/** From the first moment of a month to the first one of the next. */
export function monthRange(month: string) {
	const next = new Date(`${month}-01T00:00:00Z`);
	next.setUTCMonth(next.getUTCMonth() + 1);
	return { from: startOf(month), to: startOf(next.toISOString().slice(0, 7)) };
}
