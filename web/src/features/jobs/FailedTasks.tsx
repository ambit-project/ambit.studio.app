import { useState } from "react";
import type { JobsFailedTasksRow } from "#/api/generated/jobs/models";
import { dayAndTime } from "#/components/data/dates";
import { None } from "#/components/data/None";
import { Table } from "#/components/data/Table";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Button } from "#/components/ui/button";
import { useMe } from "#/features/auth/authQueries";
import { useRetryTask } from "#/features/jobs/jobQueries";

export function FailedTasks({ tasks, hasMore }: { tasks: JobsFailedTasksRow[]; hasMore: boolean }) {
	const mayRetry = useMe().permissions.includes("jobs.manage");
	const retry = useRetryTask();
	const [chosen, setChosen] = useState<JobsFailedTasksRow>();
	const button = (task: JobsFailedTasksRow) =>
		mayRetry && (
			<Button
				variant="outline"
				aria-label={`Retry: ${task.kindName}, ordered ${task.createdAt && dayAndTime(task.createdAt)}`}
				disabled={retry.isPending}
				focusableWhenDisabled
				onClick={() => {
					retry.reset();
					setChosen(task);
				}}
			>
				Retry
			</Button>
		);

	return (
		<>
			{retry.error && (
				<div className="md:pt-4">
					<ErrorAlert error={retry.error} />
				</div>
			)}
			<Table
				label="Failed tasks"
				head={[
					"Task",
					"Reason",
					"Ordered by",
					"Ordered",
					"Failed",
					{ name: "Attempts", className: "text-right" },
					...(mayRetry ? [{ name: "Actions", className: "w-20" }] : []),
				]}
			>
				{tasks.map((task) => (
					<tr key={task.id}>
						<td className="font-semibold">{task.kindName}</td>
						<td>{task.error}</td>
						<td>{task.actorName ?? <None />}</td>
						<td className="font-mono text-xs whitespace-nowrap">
							<Moment of={task.createdAt} />
						</td>
						<td className="font-mono text-xs whitespace-nowrap">
							<Moment of={task.failedAt} />
						</td>
						<td className="text-right font-mono text-xs">{task.attempts}</td>
						{mayRetry && <td>{button(task)}</td>}
					</tr>
				))}
			</Table>
			<ul aria-label="Failed tasks" className="md:hidden">
				{tasks.map((task) => (
					<li key={task.id} className="flex items-start gap-2 border-b py-2.5 last:border-b-0">
						<div className="grid min-w-0 flex-1 gap-0.5 wrap-anywhere">
							<span className="font-semibold">{task.kindName}</span>
							<span>{task.error}</span>
							<span className="text-muted-foreground">
								{task.actorName && `${task.actorName}, `}
								<Moment of={task.failedAt} />
							</span>
						</div>
						{button(task)}
					</li>
				))}
			</ul>
			{hasMore && (
				<p className="text-muted-foreground md:pb-4">
					These are the newest {tasks.length}. There are more.
				</p>
			)}
			<ConfirmDialog
				open={chosen !== undefined}
				title="Try this task again?"
				keep="Leave it"
				confirm="Retry"
				ordinary
				onKeep={() => setChosen(undefined)}
				onConfirm={() => {
					setChosen(undefined);
					if (chosen) {
						retry.mutate(chosen.id);
					}
				}}
			>
				{chosen?.kindName} will start in a moment. When the work is not needed any more, nothing is
				done. A mail does not go when its lead is closed or the offer is out of date.
			</ConfirmDialog>
		</>
	);
}

function Moment({ of }: { of: string | null }) {
	return of ? <time dateTime={of}>{dayAndTime(of)}</time> : <None />;
}
