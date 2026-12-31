import { Dialog } from "@base-ui/react/dialog";
import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { Check, Pencil, Trash2 } from "lucide-react";
import { useState } from "react";
import type { CrmActivitiesRow } from "#/api/generated/crm/models";
import { DetailRow } from "#/components/data/DetailRow";
import { day, dayAndTime, time } from "#/components/data/dates";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { DialogBody, DialogHeader } from "#/components/forms/FormDialog";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Button } from "#/components/ui/button";
import {
	type Activity,
	activityQuery,
	asksHow,
	useCompleteActivity,
	useDeleteActivity,
} from "#/features/activities/activityQueries";
import { kindOf } from "#/features/activities/kinds";
import { ChangeActivityWindow } from "#/features/activities/windows/ChangeActivityWindow";
import { DoneWindow } from "#/features/activities/windows/DoneWindow";
import type { WindowProps } from "#/features/activities/windows/useActivityWindows";
import { useCan } from "#/features/auth/authQueries";

const LINK = "font-medium text-foreground underline-offset-4 hover:underline";

export function ActivityWindow({
	activity,
	onClose,
	finalFocus,
}: WindowProps & { activity: Activity }) {
	// The list may be a few minutes old.
	const { data, error } = useQuery(activityQuery(activity.id));
	const complete = useCompleteActivity();
	const remove = useDeleteActivity();
	const canManage = useCan("leads.manage");
	const [step, setStep] = useState<"look" | "change" | "delete" | "done">("look");
	const busy = !data || complete.isPending || remove.isPending;
	const refused = complete.error ?? remove.error ?? error;

	if (step === "change" && data) {
		return <ChangeActivityWindow activity={data} onClose={onClose} finalFocus={finalFocus} />;
	}
	if (step === "done" && data) {
		return (
			<DoneWindow activity={data} onDone={() => {}} onClose={onClose} finalFocus={finalFocus} />
		);
	}
	const shown = data ?? activity;
	return (
		<Dialog.Root open onOpenChange={(open) => open || onClose()}>
			<Dialog.Portal>
				<Dialog.Backdrop className="fixed inset-0 z-20 bg-overlay" />
				<Dialog.Popup
					finalFocus={finalFocus}
					className="fixed top-1/2 left-1/2 z-20 flex max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-120 -translate-1/2 flex-col rounded-xl border bg-popover shadow-dialog outline-none"
				>
					<DialogHeader title={shown.title} />
					<DialogBody>
						{refused && <ErrorAlert error={refused} />}
						<Details activity={shown} leadTitle={data?.leadTitle} onLeave={onClose} />
					</DialogBody>
					{canManage && !shown.doneAt && (
						<div className="flex flex-wrap justify-end gap-2 rounded-b-xl border-t bg-muted px-4 py-2.5">
							<Button
								variant="outline"
								className="mr-auto"
								disabled={busy}
								focusableWhenDisabled
								onClick={() => setStep("delete")}
							>
								<Trash2 aria-hidden />
								Delete
							</Button>
							<Button
								variant="outline"
								disabled={busy}
								focusableWhenDisabled
								onClick={() => setStep("change")}
							>
								<Pencil aria-hidden />
								Change
							</Button>
							<Button
								disabled={busy}
								focusableWhenDisabled
								onClick={() => {
									if (data && asksHow(data)) {
										setStep("done");
									} else if (data) {
										complete.mutate(data, { onSuccess: onClose });
									}
								}}
							>
								<Check aria-hidden />
								Done
							</Button>
						</div>
					)}
				</Dialog.Popup>
			</Dialog.Portal>
			<ConfirmDialog
				open={step === "delete"}
				title={`Delete ${shown.title}?`}
				keep="Keep"
				confirm="Delete"
				onKeep={() => setStep("look")}
				onConfirm={() => {
					setStep("look");
					if (data) {
						remove.mutate(data, { onSuccess: onClose });
					}
				}}
			>
				It will disappear from the calendar. It cannot be undone.
			</ConfirmDialog>
		</Dialog.Root>
	);
}

type DetailsProps = {
	activity: Activity;
	leadTitle: CrmActivitiesRow["leadTitle"] | undefined;
	onLeave: () => void;
};

function Details({ activity, leadTitle, onLeave }: DetailsProps) {
	const { kind, startsAt, endsAt, doneAt, assigneeName, companyId, companyName, leadId } = activity;
	return (
		<dl className="grid gap-2">
			<DetailRow name="Kind">{kindOf(kind).name}</DetailRow>
			<DetailRow name="When">
				<span className="font-mono text-xs">
					{dayAndTime(startsAt)}
					{endsAt && ` – ${day(endsAt) === day(startsAt) ? time(endsAt) : dayAndTime(endsAt)}`}
				</span>
			</DetailRow>
			<DetailRow name="Person">{assigneeName}</DetailRow>
			{companyId && (
				<DetailRow name="Company">
					<Link
						to="/companies/$companyId"
						params={{ companyId }}
						onClick={onLeave}
						className={LINK}
					>
						{companyName}
					</Link>
				</DetailRow>
			)}
			{leadId && (
				<DetailRow name="Lead">
					<Link to="/leads/$leadId" params={{ leadId }} onClick={onLeave} className={LINK}>
						{leadTitle ?? "Open the lead"}
					</Link>
				</DetailRow>
			)}
			{doneAt && (
				<DetailRow name="Done">
					<span className="font-mono text-xs">{dayAndTime(doneAt)}</span>
				</DetailRow>
			)}
		</dl>
	);
}
