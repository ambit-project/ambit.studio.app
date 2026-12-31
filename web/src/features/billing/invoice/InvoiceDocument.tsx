import { useQuery } from "@tanstack/react-query";
import { Pencil, Trash2 } from "lucide-react";
import { useState } from "react";
import type { BillingInvoiceLinesRow, BillingInvoicesRow } from "#/api/generated/billing/models";
import { DataState } from "#/components/data/DataState";
import { cents } from "#/components/data/numbers";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { ActionsMenu } from "#/components/layout/ActionsMenu";
import { Section } from "#/components/layout/Section";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { dayText } from "#/components/moments/days";
import { useCan } from "#/features/auth/authQueries";
import { InvoiceLines } from "#/features/billing/invoice/InvoiceLines";
import { InvoiceParties } from "#/features/billing/invoice/InvoiceParties";
import { InvoiceSums } from "#/features/billing/invoice/InvoiceSums";
import { ChangeLineDialog, NewLineDialog } from "#/features/billing/invoice/LineDialogs";
import { documentQuery, useRemoveLine } from "#/features/billing/invoice/oneInvoiceQueries";
import { isCorrection } from "#/features/billing/invoices/statuses";

/** The invoice as it is printed. In a draft the lines can be changed. */
export function InvoiceDocument({ invoice }: { invoice: BillingInvoicesRow }) {
	const canManage = useCan("billing.manage");
	const content = useQuery(documentQuery(invoice.id));
	const remove = useRemoveLine();
	const [changed, setChanged] = useState<BillingInvoiceLinesRow>();
	const [removed, setRemoved] = useState<BillingInvoiceLinesRow>();
	const correction = isCorrection(invoice);
	const editable = canManage && !invoice.number;

	const actions = editable
		? (line: BillingInvoiceLinesRow) => (
				<ActionsMenu
					label={`Actions for ${line.description}`}
					actions={[
						{ name: "Change", icon: Pencil, onChoose: () => setChanged(line) },
						// The lines of a correction are those of its invoice.
						...(correction
							? []
							: [{ name: "Remove", icon: Trash2, onChoose: () => setRemoved(line) }]),
					]}
				/>
			)
		: undefined;

	return (
		<Section
			title={correction ? "Correction" : "Invoice"}
			action={editable && !correction && <NewLineDialog invoice={invoice} />}
		>
			<DataState query={content}>
				{({ parties, lines, vat }) => (
					<div className="grid gap-5 md:py-4">
						{remove.error && <ErrorAlert error={remove.error} />}
						{invoice.issuedOn && (
							<p>
								Issued on {dayText(invoice.issuedOn)}
								{invoice.dueOn && `, to be paid by ${dayText(invoice.dueOn)}`}
								{correction && `. Corrects ${invoice.correctedNumber}: ${invoice.reason}`}
							</p>
						)}
						<InvoiceParties parties={parties} />
						{lines.length === 0 ? (
							<p className="text-muted-foreground">There are no lines yet.</p>
						) : (
							<>
								<InvoiceLines invoice={invoice} lines={lines} actions={actions} />
								<InvoiceSums invoice={invoice} vat={vat} />
								<p className="text-right text-base font-semibold">
									{correction ? "Difference" : "To pay"}{" "}
									<span className="font-mono">
										{cents(invoice.gross)} {invoice.currencyCode}
									</span>
								</p>
							</>
						)}
						<p className="hidden text-xs text-muted-foreground print:block">
							An example made with ambit.studio.app. It is not a document for the tax office.
						</p>
					</div>
				)}
			</DataState>
			{changed && (
				<ChangeLineDialog invoice={invoice} line={changed} onClose={() => setChanged(undefined)} />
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
						remove.mutate({
							id: removed.id,
							rowVersion: invoice.rowVersion,
							name: removed.description,
						});
					}
				}}
			>
				{removed?.chargeId
					? "Its charge will wait for another invoice."
					: "It was added by hand, so it will be lost."}
			</ConfirmDialog>
		</Section>
	);
}
