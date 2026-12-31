import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import type { BillingPaymentsRow } from "#/api/generated/billing/models";
import { DataState } from "#/components/data/DataState";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { EmptyList } from "#/components/lists/EmptyList";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { Paging } from "#/components/lists/Paging";
import { SearchField } from "#/components/lists/SearchField";
import { dayText } from "#/components/moments/days";
import { Button } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { NewPaymentDialog } from "#/features/billing/payments/NewPaymentDialog";
import { PaymentCards, PaymentTable } from "#/features/billing/payments/PaymentList";
import { type PaymentFilters, STATUSES } from "#/features/billing/payments/paymentFilters";
import { paymentsQuery, paymentsTotal } from "#/features/billing/payments/paymentQueries";
import { WithdrawDialog } from "#/features/billing/payments/WithdrawDialog";

type Props = {
	filters: PaymentFilters;
	/** Changes only what it gets, and goes back to the first page unless it gets a page. */
	onFilter: (change: PaymentFilters) => void;
};

const STATUS_OPTIONS = Object.entries(STATUSES).map(([value, name]) => ({ value, name }));

export function PaymentsPage({ filters, onFilter }: Props) {
	const payments = useQuery(paymentsQuery(filters));
	const canManage = useCan("billing.manage");
	const [withdrawn, setWithdrawn] = useState<BillingPaymentsRow>();
	const button = canManage
		? (payment: BillingPaymentsRow) =>
				!payment.withdrawnAt && (
					<Button
						variant="ghost"
						size="sm"
						aria-label={`Withdraw the payment of ${payment.clientName}, ${dayText(payment.receivedOn)}`}
						onClick={() => setWithdrawn(payment)}
					>
						Withdraw
					</Button>
				)
		: undefined;
	return (
		<Page title="Payments" narrow actions={canManage && <NewPaymentDialog />}>
			<search className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<SearchField
					label="Client or title"
					maxLength={100}
					value={filters.search}
					onSearch={(search) => onFilter({ search })}
				/>
				<FilterSelect
					label="Status"
					value={filters.status}
					options={STATUS_OPTIONS}
					onChange={(status) => onFilter({ status: status as PaymentFilters["status"] })}
				/>
			</search>
			<DataState
				query={payments}
				isEmpty={({ items }) => items.length === 0}
				empty={
					<EmptyList
						page={filters.page}
						filtered={Boolean(filters.search || filters.status)}
						noMatch="No payments match these filters."
						nothing="There are no payments yet."
						onFirstPage={() => onFilter({ page: undefined })}
						onClear={() => onFilter({ search: undefined, status: undefined })}
					/>
				}
			>
				{({ items, hasMore }) => (
					<>
						<Panel busy={payments.isPlaceholderData}>
							<PaymentTable payments={items} button={button} filters={filters} onSort={onFilter} />
							<PaymentCards payments={items} button={button} />
						</Panel>
						<Paging
							page={filters.page}
							rows={items.length}
							hasMore={hasMore}
							total={paymentsTotal(filters)}
							onPage={(page) => onFilter({ page })}
						/>
					</>
				)}
			</DataState>
			{withdrawn && <WithdrawDialog payment={withdrawn} onClose={() => setWithdrawn(undefined)} />}
		</Page>
	);
}
