import { Pencil } from "lucide-react";
import type { BillingClientsRow } from "#/api/generated/billing/models";
import { toAmount } from "#/components/data/money";
import { DialogForm } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { Button } from "#/components/ui/button";
import { useSetPaymentDays } from "#/features/billing/account/accountQueries";

export function PaymentDaysDialog({ client }: { client: BillingClientsRow }) {
	const set = useSetPaymentDays();
	return (
		<FormDialog
			title="Days to pay, for new invoices"
			discardTitle="Discard the change?"
			onOpen={set.reset}
			trigger={
				<Button variant="ghost" size="icon" aria-label="Change the days to pay">
					<Pencil aria-hidden />
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={[{ name: "paymentDays", label: "Days", inputMode: "numeric" }]}
					values={{ paymentDays: String(client.paymentDays ?? "") }}
					submit="Save"
					error={set.error}
					onSave={async ({ paymentDays }) => {
						const days = toAmount(paymentDays);
						// The API takes only whole numbers, and the database says what is right.
						await set.mutateAsync({
							clientId: client.id,
							paymentDays: Number.isInteger(days) ? days : null,
						});
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
