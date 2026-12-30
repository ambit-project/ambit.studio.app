import type { DeliveryProjectsRow } from "#/api/generated/delivery/models";
import { None } from "#/components/data/None";
import { dayText, today } from "#/components/moments/days";
import { DueDay } from "#/features/projects/DueDay";
import { isClosed } from "#/features/projects/statuses";

/** The planned end. It stands out only when it has passed and the project is still open. */
export function EndDay({ project: { endsOn, status } }: { project: DeliveryProjectsRow }) {
	if (!endsOn) {
		return <None />;
	}
	return !isClosed(status) && endsOn < today() ? (
		<DueDay day={endsOn} late="late" />
	) : (
		<time dateTime={endsOn}>{dayText(endsOn)}</time>
	);
}
