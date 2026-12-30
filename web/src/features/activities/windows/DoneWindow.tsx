import { ACTION_KINDS, type ActionKind } from "#/components/data/actionKinds";
import { DialogForm } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { type Activity, useCompleteActivity } from "#/features/activities/activityQueries";
import type { WindowProps } from "#/features/activities/windows/useActivityWindows";

type Props = WindowProps & {
	activity: Pick<Activity, "id" | "title"> & { rowVersion: number | null };
	onDone: () => void;
};

const KINDS = Object.entries(ACTION_KINDS).map(([value, { name }]) => ({ value, name }));

/** How a follow-up was done, so the report of work knows what to count. */
export function DoneWindow({ activity, onDone, ...window }: Props) {
	const complete = useCompleteActivity();
	return (
		<FormDialog
			title={`Done: ${activity.title}`}
			discardTitle="Discard what you have typed?"
			onOpen={() => {}}
			{...window}
		>
			{(close) => (
				<DialogForm
					fields={[
						{ name: "action", label: "What did you do?", options: KINDS, none: "Something else" },
						{ name: "comment", label: "Comment", when: ({ action }) => action !== "" },
					]}
					values={{ action: "call", comment: "" }}
					submit="Done"
					error={complete.error}
					onSave={async ({ action, comment }) => {
						await complete.mutateAsync({
							...activity,
							action: (action as ActionKind) || null,
							comment: action ? comment : null,
						});
						onDone();
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
