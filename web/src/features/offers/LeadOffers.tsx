import { useQuery } from "@tanstack/react-query";
import type { CrmLeadsRow } from "#/api/generated/crm/models";
import { DataState } from "#/components/data/DataState";
import { Section } from "#/components/layout/Section";
import { useCan } from "#/features/auth/authQueries";
import { OfferLink, ValidAndNet } from "#/features/offers/OfferList";
import { OfferMark } from "#/features/offers/OfferMark";
import { leadOffersQuery } from "#/features/offers/offerQueries";
import { NewOfferDialog } from "#/features/offers/ValidityDialogs";

/** All offers of a lead, the newest first. */
export function LeadOffers({ lead }: { lead: CrmLeadsRow }) {
	const offers = useQuery(leadOffersQuery(lead.id));
	const canManage = useCan("leads.manage");
	return (
		<Section
			title="Offers"
			action={canManage && !lead.closedAt && <NewOfferDialog leadId={lead.id} />}
		>
			<DataState
				query={offers}
				isEmpty={({ items }) => items.length === 0}
				empty={<p>There are no offers yet.</p>}
			>
				{({ items }) => (
					<ul aria-label="Offers">
						{items.map((offer) => (
							<li
								key={offer.id}
								className="grid gap-0.5 border-b py-2.5 first:pt-0 last:border-b-0 last:pb-0"
							>
								<span className="flex flex-wrap items-center justify-between gap-x-3">
									<OfferLink offer={offer} />
									<OfferMark status={offer.status} />
								</span>
								<ValidAndNet offer={offer} />
							</li>
						))}
					</ul>
				)}
			</DataState>
		</Section>
	);
}
