import { Link } from "@tanstack/react-router";
import type { CrmOffersRow } from "#/api/generated/crm/models";
import { cents } from "#/components/data/numbers";
import { Table } from "#/components/data/Table";
import { dayText } from "#/components/moments/days";
import { OfferMark } from "#/features/offers/OfferMark";
import { type OfferFilters, sortChange, sortedBy } from "#/features/offers/offerFilters";

type Props = { offers: CrmOffersRow[] };

type TableProps = Props & { filters: OfferFilters; onSort: (change: OfferFilters) => void };

/** Columns that are only on a wide screen. */
const WIDE = "max-xl:hidden";

export function OfferTable({ offers, filters, onSort }: TableProps) {
	const sort = (column: Parameters<typeof sortedBy>[1]) => ({
		sorted: sortedBy(filters, column),
		onSort: () => onSort(sortChange(filters, column)),
	});
	return (
		<Table
			label="Offers"
			head={[
				"Number",
				{ name: "Company", sort: sort("companyName") },
				"Lead",
				"Status",
				{ name: "Valid until", sort: sort("validUntil") },
				{ name: "Owner", className: WIDE },
				{ name: "Net", className: "text-right", sort: sort("net") },
			]}
		>
			{offers.map((offer) => (
				<tr key={offer.id}>
					<td className="whitespace-nowrap">
						<OfferLink offer={offer} />
					</td>
					<td className="wrap-anywhere">{offer.companyName}</td>
					<td className="wrap-anywhere">{offer.leadTitle}</td>
					<td>
						<OfferMark status={offer.status} />
					</td>
					<td className="whitespace-nowrap">
						<time dateTime={offer.validUntil}>{dayText(offer.validUntil)}</time>
					</td>
					<td className={WIDE}>{offer.ownerName}</td>
					<td className="text-right font-mono text-xs whitespace-nowrap">
						{cents(offer.net)} {offer.currencyCode}
					</td>
				</tr>
			))}
		</Table>
	);
}

export function OfferCards({ offers }: Props) {
	return (
		<ul aria-label="Offers" className="md:hidden">
			{offers.map((offer) => (
				<li key={offer.id} className="grid gap-0.5 border-b py-2.5 last:border-b-0">
					<span className="flex flex-wrap items-center justify-between gap-x-3">
						<OfferLink offer={offer} />
						<OfferMark status={offer.status} />
					</span>
					<span className="wrap-anywhere">
						{offer.companyName}, {offer.leadTitle}
					</span>
					<ValidAndNet offer={offer} />
				</li>
			))}
		</ul>
	);
}

export const ValidAndNet = ({ offer }: { offer: CrmOffersRow }) => (
	<span className="flex flex-wrap justify-between gap-x-3">
		<span className="text-muted-foreground">Valid until {dayText(offer.validUntil)}</span>
		<span className="font-mono text-xs leading-5">
			{cents(offer.net)} {offer.currencyCode}
		</span>
	</span>
);

export const OfferLink = ({ offer }: { offer: Pick<CrmOffersRow, "id" | "number"> }) => (
	<Link
		to="/offers/$offerId"
		params={{ offerId: offer.id }}
		className="font-semibold text-primary underline-offset-4 hover:underline max-md:py-1.5"
	>
		{offer.number}
	</Link>
);
