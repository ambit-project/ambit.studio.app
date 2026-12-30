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
