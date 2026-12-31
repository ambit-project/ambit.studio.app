import { useQuery } from "@tanstack/react-query";
import type { CrmOffersRow } from "#/api/generated/crm/models";
import { DataState } from "#/components/data/DataState";
import { TextAreaField } from "#/components/fields/TextAreaField";
import { TextField } from "#/components/fields/TextField";
import { DialogForm } from "#/components/forms/DialogForm";
import { DialogBody } from "#/components/forms/FormDialog";
import { dayText } from "#/components/moments/days";
import { useMe } from "#/features/auth/authQueries";
import { type OfferMail, recipientsQuery } from "#/features/offers/offerQueries";

type Props = {
	offer: CrmOffersRow;
	error: unknown;
	/** Rejects when the API refuses. */
	onSend: (mail: OfferMail) => Promise<unknown>;
};

const RECIPIENTS = "offer-recipients";

/** A mail that is ready to go, and that the person can still change. */
export function SendOffer({ offer, error, onSend }: Props) {
	const me = useMe();
	const recipients = useQuery(recipientsQuery(offer.companyId));
	if (!recipients.data) {
		return (
			<DialogBody>
				<DataState query={recipients}>{() => null}</DataState>
			</DialogBody>
		);
	}
	return (
		<DialogForm
			fields={[
				{
					name: "recipient",
					label: "To",
					render: ({ onChange, ...control }) => (
						<div key="recipient">
							<TextField
								{...control}
								type="email"
								autoComplete="off"
								list={RECIPIENTS}
								onChange={(event) => onChange(event.target.value)}
							/>
							<datalist id={RECIPIENTS}>
								{recipients.data.map(({ name, email }) => (
									<option key={`${name} ${email}`} value={email}>
										{name}
									</option>
								))}
							</datalist>
						</div>
					),
				},
				{ name: "subject", label: "Subject" },
				{
					name: "body",
					label: "Message",
					render: ({ onChange, ...control }) => (
						<TextAreaField
							key="body"
							{...control}
							rows={9}
							hint={`${offer.number}.pdf will be attached.`}
							onChange={(event) => onChange(event.target.value)}
						/>
					),
				},
			]}
			values={{
				recipient: recipients.data[0]?.email ?? "",
				subject: `Offer ${offer.number}`,
				body: `Hello,\n\nplease find our offer attached. It is valid until ${dayText(offer.validUntil)}.\n\nKind regards\n${me.name}`,
			}}
			submit="Send"
			error={error}
			onSave={onSend}
		/>
	);
}
