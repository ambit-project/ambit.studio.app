import { Link } from "@tanstack/react-router";
import type { CrmOffersRow } from "#/api/generated/crm/models";
import { cents } from "#/components/data/numbers";
import { DataTable } from "#/components/lists/DataTable";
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
		<DataTable
			label="Offers"
			rows={offers}
			nameOf={({ number }) => number}
			addressOf={({ id }) => `/offers/${id}`}
			columns={[
				{
					name: "Number",
					cellClass: "whitespace-nowrap",
					cell: (offer) => <OfferLink offer={offer} />,
					text: ({ number }) => number,
				},
				{
					name: "Company",
					sort: sort("companyName"),
					cellClass: "wrap-anywhere",
					cell: ({ companyName }) => companyName,
					text: ({ companyName }) => companyName,
				},
				{
					name: "Lead",
					cellClass: "wrap-anywhere",
					cell: ({ leadTitle }) => leadTitle,
					text: ({ leadTitle }) => leadTitle,
				},
				{
					name: "Status",
					cell: ({ status }) => <OfferMark status={status} />,
					text: ({ status }) => status,
				},
				{
					name: "Valid until",
					sort: sort("validUntil"),
					cellClass: "whitespace-nowrap",
					cell: ({ validUntil }) => <time dateTime={validUntil}>{dayText(validUntil)}</time>,
					text: ({ validUntil }) => validUntil,
				},
				{
					name: "Owner",
					className: WIDE,
					cell: ({ ownerName }) => ownerName,
					text: ({ ownerName }) => ownerName,
				},
				{
					name: "Net",
					className: "text-right",
					sort: sort("net"),
					cellClass: "font-mono text-xs whitespace-nowrap",
					cell: ({ net, currencyCode }) => `${cents(net)} ${currencyCode}`,
					text: ({ net, currencyCode }) => `${net} ${currencyCode}`,
				},
			]}
		/>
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
		className="font-medium text-foreground underline-offset-4 hover:underline max-md:py-1.5"
	>
		{offer.number}
	</Link>
);
