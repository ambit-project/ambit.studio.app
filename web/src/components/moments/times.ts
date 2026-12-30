/** The time a person means, or nothing: 9, 9:05, 9.05 and 905. Written as 09:05, so times compare as texts. */
export function readTime(typed: string): string | undefined {
	const [, hour = "", minute = "00"] = /^(\d{1,2})(?:[:.\s]?(\d{2}))?$/.exec(typed.trim()) ?? [];
	return hour !== "" && Number(hour) < 24 && Number(minute) < 60
		? `${hour.padStart(2, "0")}:${minute}`
		: undefined;
}

const numbers = (count: number, step: number) =>
	Array.from({ length: count }, (_, index) => String(index * step).padStart(2, "0"));

export const HOURS = numbers(24, 1);

/** Any other minute can be typed. */
export const MINUTES = numbers(6, 10);
