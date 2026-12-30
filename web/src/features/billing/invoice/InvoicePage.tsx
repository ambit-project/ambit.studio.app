import { useQuery } from "@tanstack/react-query";
import { Link, useNavigate } from "@tanstack/react-router";
import { Printer, Trash2 } from "lucide-react";
import { useState } from "react";
import { ApiError } from "#/api/ApiError";
import type { BillingInvoicesRow } from "#/api/generated/billing/models";
import { DataState } from "#/components/data/DataState";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { Page } from "#/components/layout/Page";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { SuccessAlert } from "#/components/messages/SuccessAlert";
import { Button, buttonVariants } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { CorrectDialog } from "#/features/billing/invoice/CorrectDialog";
import { InvoiceDetails } from "#/features/billing/invoice/InvoiceDetails";
import { InvoiceDocument } from "#/features/billing/invoice/InvoiceDocument";
import { IssueDialog } from "#/features/billing/invoice/IssueDialog";
import {
	invoiceQuery,
	useDeleteDraft,
	useIssue,
} from "#/features/billing/invoice/oneInvoiceQueries";
import { InvoiceMark } from "#/features/billing/invoices/InvoiceMark";
import { isCorrection, nameOf } from "#/features/billing/invoices/statuses";

export function InvoicePage({ id }: { id: string }) {
	const invoice = useQuery(invoiceQuery(id));
	const { data } = invoice;
	const issue = useIssue();
	const navigate = useNavigate();
	const remove = useDeleteDraft(() => navigate({ to: "/invoices", search: { status: "draft" } }));
	const canManage = useCan("billing.manage");
	// An address cut in half is not an identifier, which is a different refusal of the API.
	if (invoice.error instanceof ApiError && [400, 404].includes(invoice.error.status)) {
		return <NoInvoice />;
	}
	return (
		<Page
			title={data ? nameOf(data) : "Invoice"}
			beside={
				data && (
					<span className="print:hidden">
						<InvoiceMark invoice={data} />
					</span>
				)
			}
			actions={
				data && (
					<div className="flex flex-wrap gap-2 print:hidden">
						{data.number && (
							<Button variant="outline" onClick={() => window.print()}>
								<Printer aria-hidden />
								Print
							</Button>
						)}
						{canManage && !data.number && (
							<>
								<DeleteDraft invoice={data} onDelete={() => remove.mutate(data)} />
								<IssueDialog invoice={data} issue={issue} />
							</>
						)}
						{canManage && data.number && !isCorrection(data) && (
							<CorrectDialog invoiceId={data.id} />
						)}
					</div>
				)
			}
			card
		>
			{remove.error && <ErrorAlert error={remove.error} />}
			{issue.data && (
				<div className="print:hidden">
					<SuccessAlert>Issued as {issue.data.number}.</SuccessAlert>
				</div>
			)}
			<DataState query={invoice}>
				{(loaded) => (
					<div className="grid items-start gap-4 lg:grid-cols-[17.5rem_1fr] print:block">
						<div className="min-w-0 print:hidden">
							<InvoiceDetails invoice={loaded} />
						</div>
						<InvoiceDocument invoice={loaded} />
					</div>
				)}
			</DataState>
		</Page>
	);
}

function DeleteDraft({ invoice, onDelete }: { invoice: BillingInvoicesRow; onDelete: () => void }) {
	const [asked, setAsked] = useState(false);
	return (
		<>
			<Button variant="outline" onClick={() => setAsked(true)}>
				<Trash2 aria-hidden />
				Delete draft
			</Button>
			<ConfirmDialog
				open={asked}
				title="Delete this draft?"
				keep="Keep it"
				confirm="Delete draft"
				onKeep={() => setAsked(false)}
				onConfirm={() => {
					setAsked(false);
					onDelete();
				}}
			>
				{isCorrection(invoice)
					? "The invoice stays as it is now."
					: "Its charges will wait for an invoice again. Lines added by hand will be lost."}
			</ConfirmDialog>
		</>
	);
}

function NoInvoice() {
	return (
		<Page title="There is no such invoice" card>
			<Link
				to="/invoices"
				className={buttonVariants({ variant: "outline", className: "justify-self-start" })}
			>
				Go to invoices
			</Link>
		</Page>
	);
}
