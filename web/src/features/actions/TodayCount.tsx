import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { ALL_KINDS, kindFor } from "#/components/data/actionKinds";
import { todayQuery } from "#/features/actions/actionQueries";
import { useCan, useMe } from "#/features/auth/authQueries";

/** How much this person has done today. Nothing until it is known, because a zero would be a lie. */
export function TodayCount() {
	const me = useMe().id;
	const seesAll = useCan("leads.all");
	const { data } = useQuery(todayQuery(me));
	if (data === undefined) {
		return null;
	}
	const counts = {
		call: data?.callsCount ?? 0,
		email: data?.emailsCount ?? 0,
		meeting: data?.meetingsCount ?? 0,
	};
	return (
		<p className="text-muted-foreground">
			Today:{" "}
			<Link
				to="/sales-activity"
				search={{ period: "day", person: seesAll ? me : undefined }}
				className="font-semibold text-foreground underline-offset-4 hover:underline"
			>
				{ALL_KINDS.map((kind) => `${counts[kind]} ${kindFor(kind, counts[kind])}`).join(" · ")}
			</Link>
		</p>
	);
}
