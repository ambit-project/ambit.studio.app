import { StatusMark } from "#/components/data/StatusMark";
import { STATUSES, type Status } from "#/features/offers/statuses";

/** The API describes a status only as a text. */
export function OfferMark({ status }: { status: string | null }) {
	const { name, tone } = STATUSES[status as Status];
	return <StatusMark tone={tone}>{name}</StatusMark>;
}
