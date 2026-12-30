import type { BillingPaymentsRow } from "#/api/generated/billing/models";
import { DialogForm } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { cents } from "#/features/billing/numbers";
import { useWithdrawPayment } from "#/features/billing/payments/paymentQueries";

/** Open from the start, because it is chosen in a row. A payment is never deleted, so the reason stays with it. */
export function WithdrawDialog({
	payment,
	onClose,
}: {
	payment: BillingPaymentsRow;
	onClose: () => void;
}) {
	const withdraw = useWithdrawPayment();
	return (
		<FormDialog
			title={`Withdraw ${cents(payment.amount)} ${payment.currencyCode} of ${payment.clientName}`}
			discardTitle="Discard the reason?"
			onOpen={withdraw.reset}
			onClose={onClose}
		>
			{(close) => (
				<DialogForm
					fields={[{ name: "reason", label: "Reason" }]}
					values={{ reason: "" }}
					submit="Withdraw payment"
					error={withdraw.error}
					onSave={async ({ reason }) => {
						await withdraw.mutateAsync({ id: payment.id, rowVersion: payment.rowVersion, reason });
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
