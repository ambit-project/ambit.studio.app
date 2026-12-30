import type { CrmLeadsRow } from "#/api/generated/crm/models";
import { money } from "#/components/data/money";

/** Each currency on its own, because nobody knows the rate. */
export function sums(leads: Pick<CrmLeadsRow, "estimatedValue" | "currencyCode">[]) {
	const cents = new Map<string, number>();
	for (const { estimatedValue, currencyCode } of leads) {
		const before = cents.get(currencyCode) ?? 0;
		cents.set(currencyCode, before + Math.round(estimatedValue * 100));
	}
	return [...cents].sort().map(([currency, sum]) => money(sum / 100, currency));
}
