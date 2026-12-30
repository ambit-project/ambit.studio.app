import type { BillingInvoiceLinesRow } from "#/api/generated/billing/models";
import { toAmount } from "#/components/data/money";

export type LineValues = Record<"description" | "quantity" | "unitPrice" | "vatCode", string>;

export const NEW_LINE: LineValues = {
	description: "",
	quantity: "1",
	unitPrice: "",
	vatCode: "23",
};

export const toLineValues = (line: BillingInvoiceLinesRow): LineValues => ({
	description: line.description,
	quantity: String(line.quantity),
	unitPrice: String(line.unitPrice),
	vatCode: line.vatCode,
});

/** What is not a number is sent as nothing, and the database says what it needs. */
export const toLineRequest = (values: LineValues) => ({
	...values,
	quantity: toAmount(values.quantity),
	unitPrice: toAmount(values.unitPrice),
});
