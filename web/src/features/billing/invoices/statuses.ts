import type { BillingInvoicesRow } from "#/api/generated/billing/models";

/** As in billing_app.invoices. */
export const STATUSES = {
	draft: { name: "Draft", tone: "info" },
	issued: { name: "Issued", tone: "warning" },
	overdue: { name: "Overdue", tone: "danger" },
	settled: { name: "Settled", tone: "success" },
} as const;

export type Status = keyof typeof STATUSES;

export const KINDS = { invoice: "Invoices", correction: "Corrections" } as const;

export type Kind = keyof typeof KINDS;

type Named = Pick<BillingInvoicesRow, "number" | "kind">;

export const isCorrection = ({ kind }: Pick<Named, "kind">) => kind === "correction";

/** A draft has no number yet. */
export const nameOf = (invoice: Named) =>
	invoice.number ?? (isCorrection(invoice) ? "Draft of a correction" : "Draft");
