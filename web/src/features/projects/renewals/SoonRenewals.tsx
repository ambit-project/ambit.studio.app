import { useQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { Section } from "#/components/layout/Section";
import { PaidUntil, ServiceName } from "#/features/projects/renewals/RenewalList";
import { useRenewButton } from "#/features/projects/renewals/useRenewButton";
import { renewalsQuery } from "#/features/projects/services/serviceQueries";

/** What has to be paid for within two weeks, for the home page. */
export function SoonRenewals() {
	const renewals = useQuery(renewalsQuery(14));
	const { button, message, windows } = useRenewButton();
	return (
		<Section title="Renewals in 14 days">
			{message}
			<DataState
				query={renewals}
				isEmpty={(items) => items.length === 0}
				empty={<p>Nothing has to be renewed in the next 14 days.</p>}
			>
				{(items) => (
					<ul aria-label="Renewals in 14 days" className="grid">
						{items.map((service) => (
							<li
								key={service.id}
								className="flex flex-wrap items-center gap-x-3 gap-y-1 border-b py-2 first:pt-0 last:border-b-0 last:pb-0"
							>
								<PaidUntil service={service} />
								<ServiceName service={service} />
								<span className="wrap-anywhere">{service.clientName}</span>
								<span className="sm:ml-auto">{button?.(service)}</span>
							</li>
						))}
					</ul>
				)}
			</DataState>
			{windows}
		</Section>
	);
}
