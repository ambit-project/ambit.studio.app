import { addDays } from "#/components/moments/days";

/** Two weeks are enough for a transfer, and two months are what the list of renewals shows. */
export function urgencyOf(day: string, today: string) {
	if (day < today) {
		return "late";
	}
	return day <= addDays(today, 14) ? "danger" : day <= addDays(today, 60) ? "warning" : "neutral";
}
