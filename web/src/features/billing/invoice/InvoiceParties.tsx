import type { ReactNode } from "react";
import type { BillingInvoicePartiesRow } from "#/api/generated/billing/models";

/** Who sells and who buys. On a draft as they are now, and later as they were on the day of issuing. */
export function InvoiceParties({ parties }: { parties: BillingInvoicePartiesRow }) {
	return (
		<div className="grid gap-4 sm:grid-cols-2 print:grid-cols-2">
			<Party title="Seller">
				{parties.sellerName ? (
					<>
						<Lines
							name={parties.sellerName}
							address={parties.sellerAddress}
							taxId={parties.sellerTaxId}
						/>
						<span>
							Account{" "}
							<span className="font-mono text-xs">{account(parties.sellerBankAccount)}</span>
						</span>
					</>
				) : (
					<span className="text-muted-foreground">
						Enter it with “Our company” on the list of invoices.
					</span>
				)}
			</Party>
			<Party title="Buyer">
				<Lines name={parties.buyerName} address={parties.buyerAddress} taxId={parties.buyerTaxId} />
				{parties.buyerCountryCode !== "PL" && <span>Country {parties.buyerCountryCode}</span>}
			</Party>
		</div>
	);
}

function Party({ title, children }: { title: string; children: ReactNode }) {
	return (
		<div className="grid content-start gap-0.5 wrap-anywhere">
			<h3 className="text-sm text-muted-foreground">{title}</h3>
			{children}
		</div>
	);
}

type LinesProps = Record<"name" | "address" | "taxId", string | null>;

const Lines = ({ name, address, taxId }: LinesProps) => (
	<>
		<span className="font-semibold">{name}</span>
		{address && <span>{address}</span>}
		{taxId && (
			<span>
				Tax number <span className="font-mono text-xs">{taxId}</span>
			</span>
		)}
	</>
);

/** In fours, as banks write it. The first group has two digits, or a country and two digits. */
const account = (number: string | null) =>
	number?.replace(/^([A-Z]{2})?(\d{2})/, "$1$2 ").replace(/(\w{4})(?=\w)/g, "$1 ");
