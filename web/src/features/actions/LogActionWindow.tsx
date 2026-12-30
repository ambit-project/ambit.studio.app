import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { ACTION_KINDS, type ActionKind } from "#/components/data/actionKinds";
import { fromMomentField, toMomentField } from "#/components/data/dates";
import { DialogForm, type FormField } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { checkMoment, MomentField } from "#/components/moments/MomentField";
import { openLeadsQuery, useLogAction } from "#/features/actions/actionQueries";

/** With whom it was, and about what when it is known. */
export type LogAbout = {
	companyId: string;
	companyName: string;
	lead?: { id: string; title: string };
};

type Props = {
	kind: ActionKind;
	about: LogAbout;
	onLogged: () => void;
	onClose: () => void;
	finalFocus: () => HTMLElement | true;
};

/** The keyboard starts in the comment, which may stay empty, so Enter is enough to save. */
export function LogActionWindow({ kind, about, onLogged, ...window }: Props) {
	const { companyId, companyName, lead } = about;
	const log = useLogAction();
	const leads = useQuery({ ...openLeadsQuery(companyId), enabled: !lead });
	const [now] = useState(() => toMomentField(new Date().toISOString()));
	// The only open lead is chosen at once, so the window waits until they are known.
	if (!lead && leads.isPending) {
		return null;
	}
	const open = leads.data?.items ?? [];
	const fields: FormField<"comment" | "leadId" | "happenedAt">[] = [
		{ name: "comment", label: "Comment" },
		{
			name: "happenedAt",
			label: "When",
			check: checkMoment,
			render: (control) => <MomentField {...control} />,
		},
	];
	if (open.length > 0) {
		fields.splice(1, 0, {
			name: "leadId",
			label: "Lead",
			options: open.map(({ id, title }) => ({ value: id, name: title })),
			none: "Not about a lead",
		});
	}
	return (
		<FormDialog
			title={`Log ${ACTION_KINDS[kind].one}: ${lead ? `${lead.title}, ` : ""}${companyName}`}
			discardTitle="Discard what you have typed?"
			onOpen={() => {}}
			{...window}
		>
			{(close) => (
				<DialogForm
					fields={fields}
					values={{
						comment: "",
						leadId: lead?.id ?? (open.length === 1 ? (open[0]?.id ?? "") : ""),
						happenedAt: now,
					}}
					submit={`Log ${ACTION_KINDS[kind].one}`}
					error={log.error}
					onSave={async ({ comment, leadId, happenedAt }) => {
						await log.mutateAsync({
							kind,
							companyId,
							leadId: leadId || null,
							comment,
							// The clock of this computer may be fast. Without a time the database takes its own.
							happenedAt: happenedAt === now ? null : fromMomentField(happenedAt),
						});
						onLogged();
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
