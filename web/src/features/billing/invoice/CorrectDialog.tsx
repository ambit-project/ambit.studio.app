import { useNavigate } from "@tanstack/react-router";
import { FilePenLine } from "lucide-react";
import { DialogForm } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { Button } from "#/components/ui/button";
import { useCorrect } from "#/features/billing/invoice/oneInvoiceQueries";

/** Opens the draft of the correction, where the lines wait to be put right. */
export function CorrectDialog({ invoiceId }: { invoiceId: string }) {
	const correct = useCorrect();
	const navigate = useNavigate();
	return (
		<FormDialog
			title="Correct this invoice"
			discardTitle="Discard the reason?"
			onOpen={correct.reset}
			trigger={
				<Button variant="outline">
					<FilePenLine aria-hidden />
					Correct
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={[{ name: "reason", label: "Reason" }]}
					values={{ reason: "" }}
					submit="Prepare correction"
					error={correct.error}
					onSave={async ({ reason }) => {
						const id = await correct.mutateAsync({ invoiceId, reason });
						close();
						await navigate({ to: "/invoices/$invoiceId", params: { invoiceId: id } });
					}}
				/>
			)}
		</FormDialog>
	);
}
