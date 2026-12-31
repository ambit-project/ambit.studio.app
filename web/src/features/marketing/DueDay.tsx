import type { MarketingRequestsRow } from "#/api/generated/marketing/models";
import { StatusMark } from "#/components/data/StatusMark";
import { dayText } from "#/components/moments/days";

/** It stands out only when the day has passed and the request is still open. The database says so. */
export function DueDay({ request: { dueOn, isLate } }: { request: MarketingRequestsRow }) {
	return isLate ? (
		<StatusMark tone="danger">{`${dayText(dueOn)}, late`}</StatusMark>
	) : (
		<time dateTime={dueOn}>{dayText(dueOn)}</time>
	);
}
