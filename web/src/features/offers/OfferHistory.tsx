import type { CrmOffersRow } from "#/api/generated/crm/models";
import { cents } from "#/components/data/numbers";
import { HistoryDialog } from "#/components/history/HistoryDialog";
import { dayText } from "#/components/moments/days";
import { OFFER_COLUMNS } from "#/features/offers/offerColumns";
import { offerChangesQuery } from "#/features/offers/offerQueries";
import { STATUSES, type Status } from "#/features/offers/statuses";

export function OfferHistory({ offer }: { offer: CrmOffersRow }) {
	return (
		<HistoryDialog
			name={offer.number}
			query={offerChangesQuery(offer.id)}
			columns={OFFER_COLUMNS}
			show={(column, value) => {
				const text = String(value);
				switch (column) {
					case "status":
						return STATUSES[text as Status]?.name ?? text;
					case "lead_id":
						// An offer never moves to another lead.
						return offer.leadTitle;
					case "valid_until":
						return dayText(text);
					case "net":
						return cents(Number(value));
					default:
						return text;
				}
			}}
		/>
	);
}
