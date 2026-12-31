import { useNavigate } from "@tanstack/react-router";
import { useState } from "react";
import { isStale } from "#/api/ApiError";
import type { CrmOffersRow } from "#/api/generated/crm/models";
import { TextAreaField } from "#/components/fields/TextAreaField";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { DialogForm } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { SuccessAlert } from "#/components/messages/SuccessAlert";
import { type OfferMail, useReadOffer, useTakeStep } from "#/features/offers/offerQueries";
import { SendOffer } from "#/features/offers/SendOffer";
import type { Step } from "#/features/offers/statuses";

type Asked = { offer: CrmOffersRow; step: Step };

/** Steps that somebody could regret ask first. */
const QUESTIONS = {
	delete: {
		title: (number: string) => `Delete ${number}?`,
		keep: "Keep it",
		confirm: "Delete draft",
		ordinary: false,
	},
	"mark-sent": {
		title: (number: string) => `Does the client have ${number}?`,
		keep: "Not yet",
		confirm: "Mark as sent",
		ordinary: true,
	},
	win: {
		title: (number: string) => `Is ${number} won?`,
		keep: "Not yet",
		confirm: "Won",
		ordinary: true,
	},
} as const;

const explain = ({ offer, step }: Asked) =>
	step === "win"
		? `The lead ${offer.leadTitle} will be won with the value of this offer, and ${offer.companyName} will be a client.`
		: step === "delete"
			? "All its lines will be lost, and its number will not be used again."
			: "This sends nothing. Use it when the client got the offer in another way. Later it cannot be changed.";

/** Takes an offer from a draft to the answer of the client. */
export function useOfferSteps() {
	const navigate = useNavigate();
	const step = useTakeStep(() => navigate({ to: "/offers" }));
	const read = useReadOffer();
	const [asked, setAsked] = useState<Asked>();
	const close = () => setAsked(undefined);
	const done = step.isSuccess ? step.variables : undefined;
	const question =
		asked && asked.step in QUESTIONS && QUESTIONS[asked.step as keyof typeof QUESTIONS];

	/** For a step with a form, which stays open after a refusal. */
	const takeAsked = async (to: Asked, more: { reason?: string; mail?: OfferMail }) => {
		try {
			await step.mutateAsync({ ...to, ...more });
		} catch (error) {
			if (isStale(error)) {
				// The person has been told. The next try is about the newest version.
				setAsked({ ...to, offer: await read(to.offer.id) });
			}
			throw error;
		}
	};

	return {
		busy: step.isPending,
		take: (offer: CrmOffersRow, to: Step) => {
			step.reset();
			if (to === "lose" || to === "send" || to in QUESTIONS) {
				setAsked({ offer, step: to });
			} else {
				step.mutate({ offer, step: to });
			}
		},
		message: (
			<>
				{step.error && !asked && <ErrorAlert error={step.error} />}
				{done?.step === "win" && (
					<SuccessAlert>
						{done.offer.number} is won, and so is the lead. {done.offer.companyName} is a client.
					</SuccessAlert>
				)}
			</>
		),
		windows: (
			<>
				{asked && question && (
					<ConfirmDialog
						open
						title={question.title(asked.offer.number)}
						keep={question.keep}
						confirm={question.confirm}
						ordinary={question.ordinary}
						onKeep={close}
						onConfirm={() => {
							close();
							step.mutate(asked);
						}}
					>
						{explain(asked)}
					</ConfirmDialog>
				)}
				{asked?.step === "send" && (
					<FormDialog
						title={`Send ${asked.offer.number}`}
						discardTitle="Discard this mail?"
						onOpen={() => {}}
						onClose={close}
					>
						{(closeWindow) => (
							<SendOffer
								offer={asked.offer}
								error={step.error}
								onSend={async (mail) => {
									await takeAsked(asked, { mail });
									closeWindow();
								}}
							/>
						)}
					</FormDialog>
				)}
				{asked?.step === "lose" && (
					<FormDialog
						title={`${asked.offer.number} is lost`}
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
												key="reason"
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
									await takeAsked(asked, { reason });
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
