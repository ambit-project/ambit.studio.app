import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import {
	CircleCheck,
	CircleX,
	type LucideIcon,
	MailCheck,
	RotateCcw,
	Send,
	Stamp,
	Trash2,
} from "lucide-react";
import { ApiError } from "#/api/ApiError";
import type { CrmOffersRow } from "#/api/generated/crm/models";
import { DataState } from "#/components/data/DataState";
import { DetailRow } from "#/components/data/DetailRow";
import { day } from "#/components/data/dates";
import { Page } from "#/components/layout/Page";
import { Section } from "#/components/layout/Section";
import { dayText } from "#/components/moments/days";
import { Button, buttonVariants } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { OfferContent } from "#/features/offers/OfferContent";
import { OfferHistory } from "#/features/offers/OfferHistory";
import { OfferMail } from "#/features/offers/OfferMail";
import { OfferMark } from "#/features/offers/OfferMark";
import { OfferPdf } from "#/features/offers/OfferPdf";
import { offerQuery } from "#/features/offers/offerQueries";
import { type Step, stepsOf } from "#/features/offers/statuses";
import { useOfferSteps } from "#/features/offers/useOfferSteps";
import { ChangeValidityDialog } from "#/features/offers/ValidityDialogs";

const BUTTONS: Record<Step, { name: string; icon: LucideIcon }> = {
	delete: { name: "Delete draft", icon: Trash2 },
	approve: { name: "Approve", icon: Stamp },
	reopen: { name: "Back to draft", icon: RotateCcw },
	"mark-sent": { name: "Mark as sent", icon: MailCheck },
	send: { name: "Send", icon: Send },
	lose: { name: "Lost", icon: CircleX },
	win: { name: "Won", icon: CircleCheck },
};

const LINK = "font-medium text-foreground underline-offset-4 hover:underline";

export function OfferPage({ id }: { id: string }) {
	const offer = useQuery(offerQuery(id));
	const steps = useOfferSteps();
	const canManage = useCan("leads.manage");
	const { data } = offer;
	// An address cut in half is not an identifier, which is a different refusal of the API.
	if (offer.error instanceof ApiError && [400, 404].includes(offer.error.status)) {
		return <NoOffer />;
	}
	const possible = data && canManage ? stepsOf(data) : [];
	const editable = possible.includes("approve");
	return (
		<Page
			title={data?.number ?? "Offer"}
			beside={data && <OfferMark status={data.status} />}
			actions={
				data && (
					<div className="flex flex-wrap gap-2">
						<OfferHistory offer={data} />
						{editable && <ChangeValidityDialog offer={data} />}
						{possible.map((step, index) => {
							const { name, icon: Icon } = BUTTONS[step];
							return (
								<Button
									key={step}
									variant={index === possible.length - 1 ? "default" : "outline"}
									disabled={steps.busy}
									focusableWhenDisabled
									onClick={() => steps.take(data, step)}
								>
									<Icon aria-hidden />
									{name}
								</Button>
							);
						})}
					</div>
				)
			}
			card
		>
			{steps.message}
			<DataState query={offer}>
				{(loaded) => (
					<div className="grid items-start gap-4 lg:grid-cols-[22rem_1fr]">
						<Details offer={loaded} />
						<OfferContent offer={loaded} editable={editable} />
					</div>
				)}
			</DataState>
			{steps.windows}
		</Page>
	);
}

function Details({ offer }: { offer: CrmOffersRow }) {
	return (
		<Section title="Details">
			<dl className="grid gap-2">
				<DetailRow name="Company">
					<Link to="/companies/$companyId" params={{ companyId: offer.companyId }} className={LINK}>
						{offer.companyName}
					</Link>
				</DetailRow>
				<DetailRow name="Lead">
					<Link to="/leads/$leadId" params={{ leadId: offer.leadId }} className={LINK}>
						{offer.leadTitle}
					</Link>
				</DetailRow>
				<DetailRow name="Owner">{offer.ownerName}</DetailRow>
				<DetailRow name="Valid until">
					<time dateTime={offer.validUntil}>{dayText(offer.validUntil)}</time>
				</DetailRow>
				{offer.pdfStatus && (
					<DetailRow name="PDF">
						<OfferPdf offer={offer} />
					</DetailRow>
				)}
				{offer.mailRecipient && (
					<DetailRow name="Mail">
						<OfferMail offer={offer} />
					</DetailRow>
				)}
				{offer.sentAt && (
					<DetailRow name="Sent">
						<time dateTime={offer.sentAt} className="font-mono text-xs">
							{day(offer.sentAt)}
						</time>
					</DetailRow>
				)}
				{offer.lostReason && <DetailRow name="Lost because">{offer.lostReason}</DetailRow>}
			</dl>
		</Section>
	);
}

/** Also when it belongs to somebody else: the database does not say that it exists. */
function NoOffer() {
	return (
		<Page title="There is no such offer" card>
			<p>It may also belong to somebody else.</p>
			<Link
				to="/offers"
				className={buttonVariants({ variant: "outline", className: "justify-self-start" })}
			>
				Go to offers
			</Link>
		</Page>
	);
}
