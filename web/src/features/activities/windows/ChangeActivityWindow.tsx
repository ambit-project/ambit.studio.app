import { isStale } from "#/api/ApiError";
import type { CrmActivitiesRow } from "#/api/generated/crm/models";
import { toMomentField } from "#/components/data/dates";
import { DialogForm } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { useOpened } from "#/components/forms/useOpened";
import { StaleNotice } from "#/components/messages/StaleNotice";
import { useChangeActivity, useReadActivity } from "#/features/activities/activityQueries";
import { toRequest, useActivityFields } from "#/features/activities/windows/activityFields";
import type { WindowProps } from "#/features/activities/windows/useActivityWindows";

type Props = WindowProps & { activity: CrmActivitiesRow };

/** The company and the lead stay as they are. */
export function ChangeActivityWindow({ activity, ...window }: Props) {
	const change = useChangeActivity();
	const read = useReadActivity();
	const { opened, loading, load } = useOpened(activity, () => read(activity.id));
	const { id, rowVersion, kind, title, startsAt, endsAt, companyId, leadId, assigneeId } = opened;
	const fields = useActivityFields({ value: assigneeId, name: opened.assigneeName ?? "Unknown" });
	return (
		<FormDialog
			title="Change task"
			discardTitle="Discard the changes?"
			onOpen={() => {}}
			{...window}
		>
			{(close) => (
				<DialogForm
					// Newer data starts the form again.
					key={rowVersion}
					fields={fields}
					values={{
						kind,
						title,
						startsAt: toMomentField(startsAt),
						endsAt: toMomentField(endsAt),
						leadId: leadId ?? "",
						assigneeId,
					}}
					submit="Save"
					error={change.error}
					notice={
						isStale(change.error) && (
							<StaleNotice
								loading={loading}
								onLoad={async () => (await load()) && change.reset()}
							/>
						)
					}
					onSave={async (values) => {
						await change.mutateAsync({ ...toRequest(values), id, rowVersion, companyId });
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
