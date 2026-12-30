import { Stamp } from "lucide-react";
import type { BillingInvoicesRow } from "#/api/generated/billing/models";
import { DialogForm } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { DayField } from "#/components/moments/DayField";
import { today } from "#/components/moments/days";
import { checkMoment } from "#/components/moments/MomentField";
import { Button } from "#/components/ui/button";
import type { useIssue } from "#/features/billing/invoice/oneInvoiceQueries";

/** The number comes from the database, together with the check of the day. */
export function IssueDialog({
	invoice,
	issue,
}: {
	invoice: BillingInvoicesRow;
	issue: ReturnType<typeof useIssue>;
}) {
	return (
		<FormDialog
			title="Issue it? Later nobody can change it"
			discardTitle="Discard the day?"
			onOpen={issue.reset}
			trigger={
				<Button>
					<Stamp aria-hidden />
					Issue
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={[
						{
							name: "issuedOn",
							label: "Day of issue",
							check: checkMoment,
							render: (control) => <DayField key="issuedOn" {...control} />,
						},
					]}
					values={{ issuedOn: today() }}
					submit="Issue"
					error={issue.error}
					onSave={async ({ issuedOn }) => {
						await issue.mutateAsync({
							id: invoice.id,
							rowVersion: invoice.rowVersion,
							issuedOn: issuedOn || null,
						});
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
