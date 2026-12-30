import { StatusMark } from "#/components/data/StatusMark";
import { dayText, today } from "#/components/moments/days";
import { urgencyOf } from "#/features/projects/urgency";

/** A day by which something has to be done. The colour says how soon, and a word says that it is too late. */
export function DueDay({ day, late }: { day: string; late: string }) {
	const urgency = urgencyOf(day, today());
	return (
		<StatusMark tone={urgency === "late" ? "danger" : urgency}>
			{urgency === "late" ? `${dayText(day)}, ${late}` : dayText(day)}
		</StatusMark>
	);
}
