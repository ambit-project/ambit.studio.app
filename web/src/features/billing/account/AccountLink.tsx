import { Link } from "@tanstack/react-router";

type Props = { clientId: string | null; clientName: string | null; currencyCode: string | null };

/** Opens the account in the currency of the row it stands in. */
export function AccountLink({ clientId, clientName, currencyCode }: Props) {
	return (
		<Link
			to="/receivables/$clientId"
			params={{ clientId: clientId ?? "" }}
			search={{
				currency: currencyCode === "EUR" || currencyCode === "USD" ? currencyCode : undefined,
			}}
			className="font-medium text-foreground underline-offset-4 wrap-anywhere hover:underline max-md:py-1.5"
		>
			{clientName}
		</Link>
	);
}
