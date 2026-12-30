import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Plus } from "lucide-react";
import { isStale } from "#/api/ApiError";
import type { BillingInvoiceLinesRow, BillingInvoicesRow } from "#/api/generated/billing/models";
import { DialogForm, type FormField } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { useOpened } from "#/components/forms/useOpened";
import { StaleNotice } from "#/components/messages/StaleNotice";
import { Button } from "#/components/ui/button";
import {
	type LineValues,
	NEW_LINE,
	toLineRequest,
	toLineValues,
} from "#/features/billing/invoice/lines";
import {
	documentQuery,
	useAddLine,
	useChangeLine,
	useReadInvoice,
	vatRatesQuery,
} from "#/features/billing/invoice/oneInvoiceQueries";
import { isCorrection } from "#/features/billing/invoices/statuses";

const NUMBERS: FormField<keyof LineValues>[] = [
	{ name: "quantity", label: "Quantity", inputMode: "decimal" },
	{ name: "unitPrice", label: "Net price", inputMode: "decimal" },
];

function useFields(): FormField<keyof LineValues>[] {
	const rates = useQuery(vatRatesQuery).data ?? [];
	return [
		{ name: "description", label: "Description" },
		...NUMBERS,
		{
			name: "vatCode",
			label: "VAT",
			options: rates.map(({ code, name }) => ({ value: code, name })),
		},
	];
}

export function NewLineDialog({ invoice }: { invoice: BillingInvoicesRow }) {
	const add = useAddLine();
	const fields = useFields();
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
					fields={fields}
					values={NEW_LINE}
					submit="Add line"
					error={add.error}
					onSave={async (values) => {
						await add.mutateAsync({
							...toLineRequest(values),
							invoiceId: invoice.id,
							// A new line does not take anything back, so the newest version is right.
							rowVersion: invoice.rowVersion,
						});
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}

type ChangeProps = {
	invoice: BillingInvoicesRow;
	line: BillingInvoiceLinesRow;
	onClose: () => void;
};

export function ChangeLineDialog({ invoice, line, onClose }: ChangeProps) {
	return (
		<FormDialog
			title={isCorrection(invoice) ? `What is right: ${line.description}` : "Change line"}
			discardTitle="Discard the changes?"
			onOpen={() => {}}
			onClose={onClose}
		>
			{(close) => <ChangeLine invoice={invoice} line={line} onClose={close} />}
		</FormDialog>
	);
}

function ChangeLine({ invoice, line, onClose }: ChangeProps) {
	const change = useChangeLine();
	const fields = useFields();
	const queryClient = useQueryClient();
	const readInvoice = useReadInvoice();
	const { opened, loading, load } = useOpened(
		{ line, rowVersion: invoice.rowVersion },
		async () => {
			// The version first: a change between the two is then refused, and not lost.
			const { rowVersion } = await readInvoice(invoice.id);
			const { lines } = await queryClient.query({ ...documentQuery(invoice.id), staleTime: 0 });
			return { line: lines.find(({ id }) => id === line.id) ?? line, rowVersion };
		},
	);
	return (
		<DialogForm
			// Newer data starts the form again.
			key={opened.rowVersion}
			fields={isCorrection(invoice) ? NUMBERS : fields}
			values={toLineValues(opened.line)}
			submit="Save"
			error={change.error}
			notice={
				isStale(change.error) && (
					<StaleNotice loading={loading} onLoad={async () => (await load()) && change.reset()} />
				)
			}
			onSave={async (typed) => {
				await change.mutateAsync({
					...toLineRequest(typed),
					id: line.id,
					rowVersion: opened.rowVersion,
				});
				onClose();
			}}
		/>
	);
}
