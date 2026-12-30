import { day } from "#/components/data/dates";
import { StatusMark } from "#/components/data/StatusMark";

/** A company becomes a client with its first won lead. */
export function ClientMark({ since }: { since: string | null }) {
	return since ? (
		<span className="inline-flex flex-wrap items-center gap-x-2">
			<StatusMark tone="success">Client</StatusMark>
			<time dateTime={since} className="font-mono text-xs text-muted-foreground">
				<span className="sr-only">since </span>
				{day(since)}
			</time>
		</span>
	) : (
		<StatusMark tone="neutral">Not a client yet</StatusMark>
	);
}
