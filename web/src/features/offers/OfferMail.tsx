import type { CrmOffersRow } from "#/api/generated/crm/models";

/** What has happened with the last mail. The page asks again until the mail server answers. */
export function OfferMail({ offer }: { offer: CrmOffersRow }) {
	const { status, mailRecipient, mailError } = offer;
	return (
		<span role="status">
			{mailError ? (
				<span className="text-destructive">
					Not sent to {mailRecipient}. {mailError}
				</span>
			) : status === "sending" ? (
				<span className="text-muted-foreground">Being sent to {mailRecipient}…</span>
			) : (
				<>Sent to {mailRecipient}</>
			)}
		</span>
	);
}
