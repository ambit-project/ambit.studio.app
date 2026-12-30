import { Banknote } from "lucide-react";
import { toAmount } from "#/components/data/money";
import { SearchChoice } from "#/components/fields/SearchChoice";
import { DialogForm, type FieldControl, type FormField } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { DayField } from "#/components/moments/DayField";
import { today } from "#/components/moments/days";
import { checkMoment } from "#/components/moments/MomentField";
import { Button } from "#/components/ui/button";
import { CURRENCY_OPTIONS, type Currency } from "#/features/billing/currencies";
import { PaymentPreview } from "#/features/billing/payments/PaymentPreview";
import { payerChoiceQuery, useAddPayment } from "#/features/billing/payments/paymentQueries";

type Name = "clientId" | "receivedOn" | "amount" | "currencyCode" | "title";

const CLIENT: FormField<Name> = {
	name: "clientId",
	label: "Client",
	render: (control) => <PayerChoice key="clientId" {...control} />,
};

const FIELDS: FormField<Name>[] = [
	{ name: "amount", label: "Amount", inputMode: "decimal" },
	{ name: "currencyCode", label: "Currency", options: CURRENCY_OPTIONS },
	{
		name: "receivedOn",
		label: "Day when it came",
		check: checkMoment,
		render: (control) => <DayField key="receivedOn" {...control} />,
	},
	{ name: "title", label: "Title of the transfer" },
];

/** On the account of a client there is nobody to choose. */
export function NewPaymentDialog({
	clientId,
	currency = "PLN",
}: {
	clientId?: string;
	currency?: Currency;
}) {
	const add = useAddPayment();
	return (
		<FormDialog
			title="New payment"
			discardTitle="Discard this payment?"
			onOpen={add.reset}
			trigger={
				<Button>
					<Banknote aria-hidden />
					New payment
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={clientId ? FIELDS : [CLIENT, ...FIELDS]}
					values={{
						clientId: clientId ?? "",
						receivedOn: today(),
						amount: "",
						currencyCode: currency,
						title: "",
					}}
					submit="Add payment"
					error={add.error}
					below={(values) => (
						<PaymentPreview
							clientId={values.clientId}
							currency={values.currencyCode}
							amount={toAmount(values.amount)}
						/>
					)}
					onSave={async (values) => {
						await add.mutateAsync({
							...values,
							clientId: values.clientId || null,
							receivedOn: values.receivedOn || null,
							amount: toAmount(values.amount),
						});
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}

function PayerChoice({ name, label, error, onChange }: FieldControl) {
	return (
		<SearchChoice
			name={name}
			label={label}
			error={error}
			placeholder="Name or tax number"
			query={payerChoiceQuery}
			nameOf={(client) => client.name}
			onChoose={(client) => onChange(client?.id ?? "")}
		>
			{(client) => (
				<span className="flex flex-wrap justify-between gap-x-3">
					<span className="wrap-anywhere">{client.name}</span>
					<span className="font-mono text-xs text-muted-foreground">{client.taxId}</span>
				</span>
			)}
		</SearchChoice>
	);
}
