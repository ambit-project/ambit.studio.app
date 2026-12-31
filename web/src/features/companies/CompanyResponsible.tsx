import { useQuery } from "@tanstack/react-query";
import { UserRound, UserRoundMinus, UserRoundPlus } from "lucide-react";
import type { CrmCompaniesRow } from "#/api/generated/crm/models";
import { salesPeopleQuery } from "#/api/peopleQueries";
import { DialogForm } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { Button } from "#/components/ui/button";
import { useCan, useMe } from "#/features/auth/authQueries";
import { useAssignCompany } from "#/features/companies/companyQueries";

type Props = { company: CrmCompaniesRow; assign: ReturnType<typeof useAssignCompany> };

/** A manager chooses anybody. A sales person takes a free company or releases their own. */
export function ResponsibleButton({ company, assign }: Props) {
	const me = useMe();
	const canGive = useCan("leads.all");
	const { id, rowVersion, responsibleId } = company;
	if (canGive) {
		return <AssignCompanyDialog company={company} />;
	}
	if (responsibleId !== null && responsibleId !== me.id) {
		return null;
	}
	const isMine = responsibleId === me.id;
	return (
		// The same button for both, so it keeps the focus.
		<Button
			variant="outline"
			disabled={assign.isPending}
			focusableWhenDisabled
			onClick={() => assign.mutate({ id, rowVersion, responsibleId: isMine ? null : me.id })}
		>
			{isMine ? <UserRoundMinus aria-hidden /> : <UserRoundPlus aria-hidden />}
			{isMine ? "Release" : "Take"}
		</Button>
	);
}

function AssignCompanyDialog({ company }: { company: CrmCompaniesRow }) {
	const assign = useAssignCompany();
	const people = useQuery(salesPeopleQuery).data ?? [];
	const { id, rowVersion, responsibleId, responsibleName } = company;
	// The present one may have left sales.
	const isKnown = responsibleId === null || people.some(({ value }) => value === responsibleId);
	return (
		<FormDialog
			title="Responsible person"
			discardTitle="Discard this choice?"
			onOpen={assign.reset}
			trigger={
				<Button variant="outline">
					<UserRound aria-hidden />
					Assign
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={[
						{
							name: "responsibleId",
							label: "Responsible",
							none: "Nobody",
							options: isKnown
								? people
								: [{ value: responsibleId, name: responsibleName ?? "Unknown" }, ...people],
						},
					]}
					values={{ responsibleId: responsibleId ?? "" }}
					submit="Save"
					error={assign.error}
					onSave={async (chosen) => {
						// After a refusal the page has the newest version, and so has the next try.
						await assign.mutateAsync({
							id,
							rowVersion,
							responsibleId: chosen.responsibleId || null,
						});
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
