import type { ReactNode } from "react";
import type { BillingPaymentsRow } from "#/api/generated/billing/models";
import { None } from "#/components/data/None";
import { StatusMark } from "#/components/data/StatusMark";
import { Table } from "#/components/data/Table";
import { dayText } from "#/components/moments/days";
import { AccountLink } from "#/features/billing/account/AccountLink";
import { cents } from "#/features/billing/numbers";
import {
	type PaymentFilters,
	sortChange,
	sortedBy,
} from "#/features/billing/payments/paymentFilters";

type Props = {
	payments: BillingPaymentsRow[];
	/** Nothing for somebody who may only look. */
	button: ((payment: BillingPaymentsRow) => ReactNode) | undefined;
};

type TableProps = Props & { filters: PaymentFilters; onSort: (change: PaymentFilters) => void };

export function PaymentTable({ payments, button, filters, onSort }: TableProps) {
	const sort = (column: Parameters<typeof sortedBy>[1]) => ({
		sorted: sortedBy(filters, column),
		onSort: () => onSort(sortChange(filters, column)),
	});
	return (
		<Table
			label="Payments"
			head={[
				{ name: "Received", sort: sort("receivedOn") },
				{ name: "Client", sort: sort("clientName") },
				"Title",
				"Status",
				{ name: "Amount", className: "text-right", sort: sort("amount") },
				...(button ? [{ name: "Actions", className: "w-28" }] : []),
			]}
		>
			{payments.map((payment) => (
				<tr key={payment.id}>
					<td className="whitespace-nowrap">
						<time dateTime={payment.receivedOn}>{dayText(payment.receivedOn)}</time>
					</td>
					<td className="wrap-anywhere">
						<AccountLink {...payment} />
					</td>
					<td className="wrap-anywhere">{payment.title ?? <None />}</td>
					<td>
						<PaymentMark payment={payment} />
					</td>
					<td className="text-right">
						<Amount payment={payment} />
					</td>
					{button && <td>{button(payment)}</td>}
				</tr>
			))}
		</Table>
	);
}

export function PaymentCards({ payments, button }: Props) {
	return (
		<ul aria-label="Payments" className="md:hidden">
			{payments.map((payment) => (
				<li key={payment.id} className="grid gap-0.5 border-b py-2.5 last:border-b-0">
					<span className="flex flex-wrap items-baseline justify-between gap-x-3">
						<AccountLink {...payment} />
						<Amount payment={payment} />
					</span>
					{payment.title && <span className="wrap-anywhere">{payment.title}</span>}
					<span className="flex flex-wrap items-center justify-between gap-x-3">
						<span className="text-muted-foreground">{dayText(payment.receivedOn)}</span>
						{payment.withdrawnAt ? <PaymentMark payment={payment} /> : button?.(payment)}
					</span>
				</li>
			))}
		</ul>
	);
}

const PaymentMark = ({ payment }: { payment: BillingPaymentsRow }) =>
	payment.withdrawnAt ? (
		<span>
			<StatusMark tone="neutral">Withdrawn</StatusMark>{" "}
			<span className="text-muted-foreground wrap-anywhere">{payment.withdrawnReason}</span>
		</span>
	) : (
		<StatusMark tone="success">Received</StatusMark>
	);

/** A withdrawn payment counts for nothing, and the word next to it says so. */
const Amount = ({ payment }: { payment: BillingPaymentsRow }) => (
	<span
		className={`font-mono text-xs whitespace-nowrap ${payment.withdrawnAt ? "text-muted-foreground line-through" : ""}`}
	>
		{cents(payment.amount)} {payment.currencyCode}
	</span>
);
