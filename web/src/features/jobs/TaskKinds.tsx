import type { ReactNode } from "react";
import type { JobsTaskKindsRow } from "#/api/generated/jobs/models";
import { dayAndTime } from "#/components/data/dates";
import { None } from "#/components/data/None";
import { StatusMark } from "#/components/data/StatusMark";
import { Table } from "#/components/data/Table";
import { duration } from "#/features/jobs/duration";

const RIGHT = "text-right";
const NUMBER = "text-right font-mono text-xs whitespace-nowrap";

export function TaskKinds({ kinds }: { kinds: JobsTaskKindsRow[] }) {
	return (
		<>
			<Table
				label="Kinds of tasks"
				head={[
					"Task",
					{ name: "Done", className: RIGHT },
					{ name: "Failed", className: RIGHT },
					{ name: "Waiting", className: RIGHT },
					{ name: "Last time", className: RIGHT },
					{ name: "Average, 7 days", className: RIGHT },
					{ name: "95% within, 7 days", className: RIGHT },
					"Last error",
				]}
			>
				{kinds.map((kind) => (
					<tr key={kind.code}>
						<td className="font-semibold">{kind.name}</td>
						<td className={NUMBER}>{kind.doneCount}</td>
						<td className={NUMBER}>
							<Failed kind={kind} />
						</td>
						<td className={NUMBER}>
							<Waiting kind={kind} />
						</td>
						<td className={NUMBER}>
							<Time of={kind.lastMs} />
						</td>
						<td className={NUMBER}>
							<Time of={kind.averageMs} />
						</td>
						<td className={NUMBER}>
							<Time of={kind.p95Ms} />
						</td>
						<td>
							<LastError kind={kind} />
						</td>
					</tr>
				))}
			</Table>
			<ul aria-label="Kinds of tasks" className="md:hidden">
				{kinds.map((kind) => (
					<li key={kind.code} className="grid gap-1 border-b py-2.5 last:border-b-0">
						<span className="font-semibold">{kind.name}</span>
						<dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-0.5">
							<Detail name="Done">{kind.doneCount}</Detail>
							<Detail name="Failed">
								<Failed kind={kind} />
							</Detail>
							<Detail name="Waiting">
								<Waiting kind={kind} />
							</Detail>
							<Detail name="Last time">
								<Time of={kind.lastMs} />
							</Detail>
							<Detail name="Average, 7 days">
								<Time of={kind.averageMs} />
							</Detail>
							<Detail name="95% within, 7 days">
								<Time of={kind.p95Ms} />
							</Detail>
							<Detail name="Last error">
								<LastError kind={kind} />
							</Detail>
						</dl>
					</li>
				))}
			</ul>
		</>
	);
}

function Detail({ name, children }: { name: string; children: ReactNode }) {
	return (
		<>
			<dt className="text-muted-foreground">{name}</dt>
			<dd className="wrap-anywhere">{children}</dd>
		</>
	);
}

function Failed({ kind: { failedCount } }: { kind: JobsTaskKindsRow }) {
	return failedCount ? <StatusMark tone="danger">{String(failedCount)}</StatusMark> : 0;
}

/** Since when says more than how many: one that waits for an hour means that the worker has a problem. */
function Waiting({ kind: { waitingCount, waitingSince } }: { kind: JobsTaskKindsRow }) {
	return (
		<>
			{waitingCount}
			{waitingSince && (
				<span className="text-muted-foreground">
					{" since "}
					<time dateTime={waitingSince}>{dayAndTime(waitingSince)}</time>
				</span>
			)}
		</>
	);
}

function Time({ of }: { of: number | null }) {
	return of === null ? <None /> : duration(of);
}

function LastError({ kind: { lastError, lastErrorAt } }: { kind: JobsTaskKindsRow }) {
	return lastError && lastErrorAt ? (
		<>
			{lastError}{" "}
			<time
				dateTime={lastErrorAt}
				className="font-mono text-xs whitespace-nowrap text-muted-foreground"
			>
				{dayAndTime(lastErrorAt)}
			</time>
		</>
	) : (
		<None />
	);
}
