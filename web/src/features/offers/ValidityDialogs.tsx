import { useNavigate } from "@tanstack/react-router";
import { Pencil, Plus } from "lucide-react";
import { isStale } from "#/api/ApiError";
import type { CrmOffersRow } from "#/api/generated/crm/models";
import { DialogForm, type FormField } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { useOpened } from "#/components/forms/useOpened";
import { StaleNotice } from "#/components/messages/StaleNotice";
import { DayField } from "#/components/moments/DayField";
import { addDays, today } from "#/components/moments/days";
import { checkMoment } from "#/components/moments/MomentField";
import { Button } from "#/components/ui/button";
import { useChangeOffer, useCreateOffer, useReadOffer } from "#/features/offers/offerQueries";

const FIELDS: FormField<"validUntil">[] = [
	{
		name: "validUntil",
		label: "Valid until",
		check: checkMoment,
		render: (control) => <DayField key="validUntil" {...control} />,
	},
];

/** Opens the draft, where the lines are added. */
export function NewOfferDialog({ leadId }: { leadId: string }) {
	const create = useCreateOffer();
	const navigate = useNavigate();
	return (
		<FormDialog
			title="New offer"
			discardTitle="Discard this offer?"
			onOpen={create.reset}
			trigger={
				<Button variant="outline">
					<Plus aria-hidden />
					New offer
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={FIELDS}
					values={{ validUntil: addDays(today(), 30) }}
					submit="Prepare draft"
					error={create.error}
					onSave={async ({ validUntil }) => {
						const id = await create.mutateAsync({ leadId, validUntil: validUntil || null });
						close();
						await navigate({ to: "/offers/$offerId", params: { offerId: id } });
					}}
				/>
			)}
		</FormDialog>
	);
}

export function ChangeValidityDialog({ offer }: { offer: CrmOffersRow }) {
	return (
		<FormDialog
			title={`Change ${offer.number}`}
			discardTitle="Discard the changes?"
			onOpen={() => {}}
			trigger={
				<Button variant="outline">
					<Pencil aria-hidden />
					Change
				</Button>
			}
		>
			{(close) => <ChangeValidity offer={offer} onClose={close} />}
		</FormDialog>
	);
}

function ChangeValidity({ offer, onClose }: { offer: CrmOffersRow; onClose: () => void }) {
	const change = useChangeOffer();
	const read = useReadOffer();
	const { opened, loading, load } = useOpened(offer, () => read(offer.id));
	return (
		<DialogForm
			// Newer data starts the form again.
			key={opened.rowVersion}
			fields={FIELDS}
			values={{ validUntil: opened.validUntil }}
			submit="Save"
			error={change.error}
			notice={
				isStale(change.error) && (
					<StaleNotice loading={loading} onLoad={async () => (await load()) && change.reset()} />
				)
			}
			onSave={async ({ validUntil }) => {
				await change.mutateAsync({
					id: offer.id,
					rowVersion: opened.rowVersion,
					validUntil: validUntil || null,
				});
				onClose();
			}}
		/>
	);
}
