import type { BillingChargesRow } from "#/api/generated/billing/models";
import { DialogForm } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { useSkipCharge } from "#/features/billing/charges/chargeQueries";

/** Open from the start, because it is chosen in a row. */
export function SkipDialog({
	charge,
	onClose,
}: {
	charge: BillingChargesRow;
	onClose: () => void;
}) {
	const skip = useSkipCharge();
	return (
		<FormDialog
			title={`Do not invoice ${charge.name}`}
			discardTitle="Discard the reason?"
			onOpen={skip.reset}
			onClose={onClose}
		>
			{(close) => (
				<DialogForm
					fields={[{ name: "reason", label: "Reason" }]}
					values={{ reason: "" }}
					submit="Do not invoice"
					error={skip.error}
					onSave={async ({ reason }) => {
						await skip.mutateAsync({ id: charge.id, reason });
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
