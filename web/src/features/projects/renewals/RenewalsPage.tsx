import { useQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { ViewSwitch } from "#/components/lists/ViewSwitch";
import { RenewalCards, RenewalTable } from "#/features/projects/renewals/RenewalList";
import { DAYS, type Days } from "#/features/projects/renewals/renewalFilters";
import { useMonthlyRenewal } from "#/features/projects/renewals/useMonthlyRenewal";
import { useRenewButton } from "#/features/projects/renewals/useRenewButton";
import { renewalsQuery } from "#/features/projects/services/serviceQueries";

type Props = { days: Days; onDays: (days: Days) => void };

const VIEWS = DAYS.map((days) => ({ name: days === 365 ? "A year" : `${days} days`, value: days }));

export function RenewalsPage({ days, onDays }: Props) {
	const renewals = useQuery(renewalsQuery(days));
	const { button, message, windows } = useRenewButton();
	const monthly = useMonthlyRenewal();
	return (
		<Page
			title="Renewals"
			actions={
				<div className="flex flex-wrap items-center gap-2">
					{monthly.button}
					<ViewSwitch label="How far ahead" views={VIEWS} value={days} onChange={onDays} />
				</div>
			}
		>
			{monthly.message ?? message}
			<DataState
				query={renewals}
				isEmpty={(items) => items.length === 0}
				empty={<p>Nothing has to be renewed in this time.</p>}
			>
				{(items) => (
					<Panel busy={renewals.isPlaceholderData}>
						<RenewalTable renewals={items} button={button} />
						<RenewalCards renewals={items} button={button} />
					</Panel>
				)}
			</DataState>
			{windows}
			{monthly.window}
		</Page>
	);
}
