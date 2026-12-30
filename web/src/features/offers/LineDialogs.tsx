import { useQueryClient } from "@tanstack/react-query";
import { Plus } from "lucide-react";
import { isStale } from "#/api/ApiError";
import type { CrmOfferLinesRow, CrmOffersRow } from "#/api/generated/crm/models";
import { toAmount } from "#/components/data/money";
import { DialogForm, type FormField } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { useOpened } from "#/components/forms/useOpened";
import { StaleNotice } from "#/components/messages/StaleNotice";
import { Button } from "#/components/ui/button";
import {
	linesQuery,
	useAddLine,
	useChangeLine,
	useReadOffer,
} from "#/features/offers/offerQueries";

type Values = Record<"description" | "quantity" | "unitPrice", string>;

const FIELDS: FormField<keyof Values>[] = [
	{ name: "description", label: "Description" },
	{ name: "quantity", label: "Quantity", inputMode: "decimal" },
	{ name: "unitPrice", label: "Net price", inputMode: "decimal" },
];

/** What is not a number is sent as nothing, and the database says what it needs. */
const toRequest = ({ description, quantity, unitPrice }: Values) => ({
	description,
	quantity: toAmount(quantity),
	unitPrice: toAmount(unitPrice),
});

export function NewLineDialog({ offer }: { offer: CrmOffersRow }) {
	const add = useAddLine();
	return (
		<FormDialog
			title="New line"
			discardTitle="Discard this line?"
			onOpen={add.reset}
			trigger={
				<Button variant="outline">
					<Plus aria-hidden />
					New line
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={FIELDS}
					values={{ description: "", quantity: "1", unitPrice: "" }}
					submit="Add line"
					error={add.error}
					onSave={async (values) => {
						await add.mutateAsync({
							...toRequest(values),
							offerId: offer.id,
							// A new line does not take anything back, so the newest version is right.
							rowVersion: offer.rowVersion,
						});
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}

type ChangeProps = { offer: CrmOffersRow; line: CrmOfferLinesRow; onClose: () => void };

export function ChangeLineDialog({ offer, line, onClose }: ChangeProps) {
	return (
		<FormDialog
			title="Change line"
			discardTitle="Discard the changes?"
			onOpen={() => {}}
			onClose={onClose}
		>
			{(close) => <ChangeLine offer={offer} line={line} onClose={close} />}
		</FormDialog>
	);
}

function ChangeLine({ offer, line, onClose }: ChangeProps) {
	const change = useChangeLine();
	const queryClient = useQueryClient();
	const readOffer = useReadOffer();
	const { opened, loading, load } = useOpened({ line, rowVersion: offer.rowVersion }, async () => {
		// The version first: a change between the two is then refused, and not lost.
		const { rowVersion } = await readOffer(offer.id);
		const lines = await queryClient.query({ ...linesQuery(offer.id), staleTime: 0 });
		return { line: lines.find(({ id }) => id === line.id) ?? line, rowVersion };
	});
	return (
		<DialogForm
			// Newer data starts the form again.
			key={opened.rowVersion}
			fields={FIELDS}
			values={{
				description: opened.line.description,
				quantity: String(opened.line.quantity),
				unitPrice: String(opened.line.unitPrice),
			}}
			submit="Save"
			error={change.error}
			notice={
				isStale(change.error) && (
					<StaleNotice loading={loading} onLoad={async () => (await load()) && change.reset()} />
				)
			}
			onSave={async (values) => {
				await change.mutateAsync({
					...toRequest(values),
					id: line.id,
					rowVersion: opened.rowVersion,
				});
				onClose();
			}}
		/>
	);
}
