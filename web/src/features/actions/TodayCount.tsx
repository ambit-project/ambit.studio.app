import { useQuery } from "@tanstack/react-query";
import { ACTION_KINDS, type ActionKind } from "#/components/data/actionKinds";
import { todayQuery } from "#/features/actions/actionQueries";
import { useMe } from "#/features/auth/authQueries";

/** How much this person has done today. Nothing until it is known, because a zero would be a lie. */
export function TodayCount() {
	const { data } = useQuery(todayQuery(useMe().id));
	if (data === undefined) {
		return null;
	}
	const texts = [
		count("call", data?.callsCount),
		count("email", data?.emailsCount),
		count("meeting", data?.meetingsCount),
	];
	return (
		<p className="text-muted-foreground">
			Today: <strong className="text-foreground">{texts.join(" · ")}</strong>
		</p>
	);
}

function count(kind: ActionKind, value: number | null | undefined) {
	const { one, many } = ACTION_KINDS[kind];
	return `${value ?? 0} ${value === 1 ? one : many}`;
}
