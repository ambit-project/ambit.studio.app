const DAY_AND_TIME = new Intl.DateTimeFormat("en-GB", {
	day: "2-digit",
	month: "2-digit",
	year: "numeric",
	hour: "2-digit",
	minute: "2-digit",
});

/** In the time zone of the person who looks. */
export const dayAndTime = (value: string) => DAY_AND_TIME.format(new Date(value));

const DAY = new Intl.DateTimeFormat("en-GB", { day: "2-digit", month: "2-digit", year: "numeric" });

/** The day of a moment, also in the time zone of the person who looks. */
export const day = (value: string) => DAY.format(new Date(value));

const TIME = new Intl.DateTimeFormat("en-GB", { hour: "2-digit", minute: "2-digit" });

export const time = (value: string) => TIME.format(new Date(value));

const two = (number: number) => String(number).padStart(2, "0");

/** The day of a moment as in an address, e.g. 2026-12-30. */
export function dayKey(moment: Date | string) {
	const date = new Date(moment);
	return `${date.getFullYear()}-${two(date.getMonth() + 1)}-${two(date.getDate())}`;
}

const DAY_IN_POLAND = new Intl.DateTimeFormat("sv-SE", { timeZone: "Europe/Warsaw" });

/** The same in Poland, where the reports of the database count days. */
export const dayInPoland = (moment: Date) => DAY_IN_POLAND.format(moment);

const TIME_IN_POLAND = new Intl.DateTimeFormat("en-GB", {
	hour: "2-digit",
	minute: "2-digit",
	timeZone: "Europe/Warsaw",
});

export const timeInPoland = (value: string) => TIME_IN_POLAND.format(new Date(value));

/** What a field with a day and a time holds, e.g. 2026-12-30T09:00. It knows nothing about time zones. */
export function toMomentField(value: string | null) {
	if (!value) {
		return "";
	}
	const date = new Date(value);
	return `${dayKey(date)}T${two(date.getHours())}:${two(date.getMinutes())}`;
}

/** Back to a moment. Nothing when the field is empty. */
export const fromMomentField = (text: string) => (text ? new Date(text).toISOString() : null);
