import { useState } from "react";
import { isStale } from "#/api/ApiError";
import type { CrmLeadsRow } from "#/api/generated/crm/models";
import { TextAreaField } from "#/components/fields/TextAreaField";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { DialogForm } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { SuccessAlert } from "#/components/messages/SuccessAlert";
import { type Step, useReadLead, useTakeStep } from "#/features/leads/leadQueries";
import { stageOf } from "#/features/leads/stages";

/** Moves leads through their stages, the same on the board and on the page of a lead. Closing one asks first. */
export function useLeadSteps() {
	const step = useTakeStep();
	const read = useReadLead();
	const [asked, setAsked] = useState<{ lead: CrmLeadsRow; step: "won" | "lost" }>();
	const close = () => setAsked(undefined);
	const done = step.isSuccess ? step.variables : undefined;

	return {
		take: (lead: CrmLeadsRow, to: Step) => {
			step.reset();
			if (to === "won" || to === "lost") {
				setAsked({ lead, step: to });
			} else {
				step.mutate({ lead, step: to });
			}
		},
		/** The lead on its way to another stage. */
		moving: step.isPending ? step.variables.lead.id : undefined,
		moved: done?.lead.id,
		/** What came out of it. Belongs at the top of the page. */
		message: (
			<>
				{step.error && !asked && <ErrorAlert error={step.error} />}
				{done?.step === "won" && (
					<SuccessAlert>
						{done.lead.title} is won. {done.lead.companyName} is a client. It will appear in
						projects shortly.
					</SuccessAlert>
				)}
				<p role="status" className="sr-only">
					{done && done.step !== "won" && `${done.lead.title}: ${resultOf(done.step)}`}
				</p>
			</>
		),
		windows: (
			<>
				<ConfirmDialog
					open={asked?.step === "won"}
					title={`Is ${asked?.lead.title} won?`}
					keep="Not yet"
					confirm="Won"
					ordinary
					onKeep={close}
					onConfirm={() => {
						close();
						if (asked) {
							step.mutate(asked);
						}
					}}
				>
					The lead will be closed, its value will count as a sale, and {asked?.lead.companyName}{" "}
					will be a client.
				</ConfirmDialog>
				{asked?.step === "lost" && (
					<FormDialog
						title={`${asked.lead.title} is lost`}
						discardTitle="Discard the reason?"
						onOpen={() => {}}
						onClose={close}
					>
						{(closeWindow) => (
							<DialogForm
								fields={[
									{
										name: "reason",
										label: "Why?",
										render: ({ onChange, ...control }) => (
											<TextAreaField
												{...control}
												onChange={(event) => onChange(event.target.value)}
											/>
										),
									},
								]}
								values={{ reason: "" }}
								submit="Close as lost"
								error={step.error}
								onSave={async ({ reason }) => {
									try {
										await step.mutateAsync({ ...asked, reason });
									} catch (error) {
										if (isStale(error)) {
											// The person has been told. The next try is about the newest version.
											setAsked({ ...asked, lead: await read(asked.lead.id) });
										}
										throw error;
									}
									closeWindow();
								}}
							/>
						)}
					</FormDialog>
				)}
			</>
		),
	};
}

const resultOf = (step: Step) => (step === "reopen" ? "open again" : stageOf(step).name);
