import { useState } from "react";
import type { DeliveryProjectsRow } from "#/api/generated/delivery/models";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { useChangeStatus } from "#/features/projects/projectQueries";
import { type Status, statusOf } from "#/features/projects/statuses";

/** Moves a project through its statuses. The two that cannot be undone ask first. */
export function useProjectSteps(project: DeliveryProjectsRow | undefined) {
	const change = useChangeStatus();
	const [asked, setAsked] = useState<"done" | "cancelled">();
	const close = () => setAsked(undefined);
	const move = (status: Status) => project && change.mutate({ project, status });
	const confirm = (status: Status) => () => {
		close();
		move(status);
	};
	return {
		busy: change.isPending,
		take: (status: Status) => {
			change.reset();
			if (status === "done" || status === "cancelled") {
				setAsked(status);
			} else {
				move(status);
			}
		},
		/** What came out of it. Belongs at the top of the page. */
		message: (
			<>
				{change.error && <ErrorAlert error={change.error} />}
				<p role="status" className="sr-only">
					{change.isSuccess &&
						`${change.variables.project.name}: ${statusOf(change.variables.status).name}`}
				</p>
			</>
		),
		windows: (
			<>
				<ConfirmDialog
					open={asked === "done"}
					title={`Is ${project?.name} done?`}
					keep="Not yet"
					confirm="Done"
					ordinary
					onKeep={close}
					onConfirm={confirm("done")}
				>
					The project will be closed for good. Domains and other services with a renewal stay
					active.
				</ConfirmDialog>
				<ConfirmDialog
					open={asked === "cancelled"}
					title={`Cancel ${project?.name}?`}
					keep="Keep the project"
					confirm="Cancel project"
					onKeep={close}
					onConfirm={confirm("cancelled")}
				>
					The project will be closed for good, and its unfinished work paid for once will be
					cancelled. Services paid for each month or year stay active.
				</ConfirmDialog>
			</>
		),
	};
}
