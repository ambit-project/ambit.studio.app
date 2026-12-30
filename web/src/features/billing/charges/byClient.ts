import type { BillingChargesRow } from "#/api/generated/billing/models";

export type ClientCharges = {
	id: string;
	name: string;
	charges: BillingChargesRow[];
	/** One for each currency, because they are never added together. */
	sums: { currency: string; net: number }[];
};

/** Clients in the order of the list, each with the oldest charge first. */
export function byClient(charges: BillingChargesRow[]): ClientCharges[] {
	const clients = new Map<string, ClientCharges>();
	for (const charge of charges) {
		const { clientId: id, clientName: name, currencyCode: currency, netPrice } = charge;
		const client = clients.get(id) ?? { id, name, charges: [], sums: [] };
		clients.set(id, client);
		client.charges.push(charge);
		const sum = client.sums.find((one) => one.currency === currency);
		if (sum) {
			sum.net += netPrice;
		} else {
			client.sums.push({ currency, net: netPrice });
		}
	}
	for (const client of clients.values()) {
		client.charges.sort((a, b) => a.chargedAt.localeCompare(b.chargedAt));
	}
	return [...clients.values()];
}
