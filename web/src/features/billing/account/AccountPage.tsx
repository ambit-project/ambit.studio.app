import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { ApiError } from "#/api/ApiError";
import type { BillingClientsRow } from "#/api/generated/billing/models";
import { DataState } from "#/components/data/DataState";
import { DetailRow } from "#/components/data/DetailRow";
import { cents } from "#/components/data/numbers";
import { Page } from "#/components/layout/Page";
import { Section } from "#/components/layout/Section";
import { ViewSwitch } from "#/components/lists/ViewSwitch";
import { buttonVariants } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { clientQuery, statementQuery } from "#/features/billing/account/accountQueries";
import { PaymentDaysDialog } from "#/features/billing/account/PaymentDaysDialog";
import { StatementCards, StatementTable } from "#/features/billing/account/Statement";
import { CURRENCY_OPTIONS, type Currency } from "#/features/billing/currencies";
import { NewPaymentDialog } from "#/features/billing/payments/NewPaymentDialog";

type Props = { id: string; currency: Currency; onCurrency: (currency: Currency) => void };

export function AccountPage({ id, currency, onCurrency }: Props) {
	const client = useQuery(clientQuery(id));
	const canManage = useCan("billing.manage");
	// An address cut in half is not an identifier, which is a different refusal of the API.
	if (client.error instanceof ApiError && [400, 404].includes(client.error.status)) {
		return <NoClient />;
	}
	return (
		<Page
			title={client.data?.name ?? "Client account"}
			actions={
				canManage &&
				client.data && <NewPaymentDialog key={currency} clientId={id} currency={currency} />
			}
			card
		>
			<DataState query={client}>
				{(loaded) => (
					<div className="grid items-start gap-4 lg:grid-cols-[17.5rem_1fr]">
						<ClientDetails client={loaded} />
						<Statement id={id} currency={currency} onCurrency={onCurrency} />
					</div>
				)}
			</DataState>
		</Page>
	);
}

function Statement({ id, currency, onCurrency }: Props) {
	const statement = useQuery(statementQuery(id, currency));
	return (
		<Section
			title="Invoices and payments"
			action={
				<ViewSwitch
					label="Currency"
					views={CURRENCY_OPTIONS}
					value={currency}
					onChange={onCurrency}
				/>
			}
		>
			<DataState
				query={statement}
				isEmpty={(rows) => rows.length === 0}
				empty={<p>There is nothing in {currency}.</p>}
			>
				{(rows) => (
					<div aria-busy={statement.isPlaceholderData} className="grid gap-3">
						<StatementTable rows={rows} />
						<StatementCards rows={rows} />
						<Balance value={rows.at(-1)?.balance ?? 0} currency={currency} />
					</div>
				)}
			</DataState>
		</Section>
	);
}

function Balance({ value, currency }: { value: number; currency: Currency }) {
	return (
		<p className="text-right text-base font-semibold md:pb-3">
			{value === 0 ? (
				"Everything is settled"
			) : (
				<>
					{value > 0 ? "To pay" : "Overpaid"}{" "}
					<span className="font-mono">
						{cents(Math.abs(value))} {currency}
					</span>
				</>
			)}
		</p>
	);
}

function ClientDetails({ client }: { client: BillingClientsRow }) {
	const canManage = useCan("billing.manage");
	return (
		<Section title="Details">
			<dl className="grid gap-2">
				<DetailRow name="Tax number">{client.taxId}</DetailRow>
				<DetailRow name="Address">{client.address}</DetailRow>
				<DetailRow name="Country">{client.countryCode}</DetailRow>
				<DetailRow name="E-mail">{client.email}</DetailRow>
				<DetailRow name="Days to pay">
					<span className="flex items-center gap-1">
						{client.paymentDays}
						{canManage && <PaymentDaysDialog client={client} />}
					</span>
				</DetailRow>
			</dl>
		</Section>
	);
}

function NoClient() {
	return (
		<Page title="There is no such client" card>
			<Link
				to="/receivables"
				className={buttonVariants({ variant: "outline", className: "justify-self-start" })}
			>
				Go to receivables
			</Link>
		</Page>
	);
}
