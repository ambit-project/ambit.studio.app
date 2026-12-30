import { dayKey, toMomentField } from "#/components/data/dates";
import { DialogForm } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { type About, useCreateActivity } from "#/features/activities/activityQueries";
import { addDays } from "#/features/activities/calendar/days";
import { LEAD, toRequest, useActivityFields } from "#/features/activities/windows/activityFields";
import type { WindowProps } from "#/features/activities/windows/useActivityWindows";
import { useMe } from "#/features/auth/authQueries";

type Props = WindowProps & {
	/** Without it a lead can be chosen. */
	about: About | undefined;
	start: string | undefined;
};

export function NewActivityWindow({ about, start, ...window }: Props) {
	const create = useCreateActivity();
	const fields = useActivityFields();
	const me = useMe();
	const leadId = about && "leadId" in about ? about.leadId : "";
	return (
		<FormDialog
			title={leadId ? "Plan next step" : "New task"}
			discardTitle="Discard this task?"
			onOpen={() => {}}
			{...window}
		>
			{(close) => (
				<DialogForm
					fields={about ? fields : [...fields, LEAD]}
					values={{
						kind: leadId ? "follow_up" : "task",
						title: "",
						startsAt: start ?? (leadId ? tomorrow() : nextHour()),
						endsAt: "",
						leadId,
						assigneeId: me.id,
					}}
					submit="Add task"
					error={create.error}
					onSave={async (values) => {
						await create.mutateAsync({ ...about, ...toRequest(values) });
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}

const tomorrow = () => `${addDays(dayKey(new Date()), 1)}T09:00`;

function nextHour() {
	const date = new Date();
	date.setHours(date.getHours() + 1, 0, 0, 0);
	return toMomentField(date.toISOString());
}
