import { useQuery } from "@tanstack/react-query";
import { Pencil, Trash2 } from "lucide-react";
import { useState } from "react";
import type { CrmOfferLinesRow, CrmOffersRow } from "#/api/generated/crm/models";
import { DataState } from "#/components/data/DataState";
import { cents } from "#/components/data/numbers";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { ActionsMenu } from "#/components/layout/ActionsMenu";
import { Section } from "#/components/layout/Section";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { ChangeLineDialog, NewLineDialog } from "#/features/offers/LineDialogs";
import { OfferLines } from "#/features/offers/OfferLines";
import { linesQuery, useRemoveLine } from "#/features/offers/offerQueries";

/** What is offered and for how much. In a draft the lines can be changed. */
export function OfferContent({ offer, editable }: { offer: CrmOffersRow; editable: boolean }) {
	const lines = useQuery(linesQuery(offer.id));
	const remove = useRemoveLine();
	const [changed, setChanged] = useState<CrmOfferLinesRow>();
	const [removed, setRemoved] = useState<CrmOfferLinesRow>();

	const actions = editable
		? (line: CrmOfferLinesRow) => (
				<ActionsMenu
					label={`Actions for ${line.description}`}
					actions={[
						{ name: "Change", icon: Pencil, onChoose: () => setChanged(line) },
						{ name: "Remove", icon: Trash2, onChoose: () => setRemoved(line) },
					]}
				/>
			)
		: undefined;

	return (
		<Section title="What we offer" action={editable && <NewLineDialog offer={offer} />}>
			{remove.error && <ErrorAlert error={remove.error} />}
			<DataState
				query={lines}
				isEmpty={(items) => items.length === 0}
				empty={<p className="text-muted-foreground">There are no lines yet.</p>}
			>
				{(items) => (
					<div className="grid gap-4 md:py-4">
						<OfferLines lines={items} actions={actions} />
						<p className="text-right text-base font-semibold">
							Net total{" "}
							<span className="font-mono">
								{cents(offer.net)} {offer.currencyCode}
							</span>
						</p>
					</div>
				)}
			</DataState>
			{changed && (
				<ChangeLineDialog offer={offer} line={changed} onClose={() => setChanged(undefined)} />
			)}
			<ConfirmDialog
				open={removed !== undefined}
				title="Remove this line?"
				keep="Keep it"
				confirm="Remove"
				onKeep={() => setRemoved(undefined)}
				onConfirm={() => {
					setRemoved(undefined);
					if (removed) {
						remove.mutate({ id: removed.id, rowVersion: offer.rowVersion });
					}
				}}
			>
				{removed?.description} will not be in this offer.
			</ConfirmDialog>
		</Section>
	);
}
