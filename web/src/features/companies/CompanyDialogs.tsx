import { useQuery } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { Pencil, Plus } from "lucide-react";
import { isStale } from "#/api/ApiError";
import type { CrmCompaniesRow } from "#/api/generated/crm/models";
import { salesPeopleQuery } from "#/api/peopleQueries";
import {
	type CompanyName,
	companyValues,
	EMPTY_COMPANY,
	toCompanyRequest,
	useCompanyFields,
} from "#/components/companies/companyFields";
import { DialogForm, type FormField } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { useOpened } from "#/components/forms/useOpened";
import { StaleNotice } from "#/components/messages/StaleNotice";
import { Button } from "#/components/ui/button";
import { useCan, useMe } from "#/features/auth/authQueries";
import {
	useChangeCompany,
	useCreateCompany,
	useReadCompany,
} from "#/features/companies/companyQueries";

export function NewCompanyDialog() {
	const create = useCreateCompany();
	const navigate = useNavigate();
	const me = useMe();
	const canGive = useCan("leads.all");
	const people = useQuery({ ...salesPeopleQuery, enabled: canGive }).data;
	const fields: FormField<CompanyName | "responsibleId">[] = [
		...useCompanyFields(EMPTY_COMPANY),
		{
			name: "responsibleId",
			label: "Responsible",
			// Only a manager gives a company to somebody else.
			options: people ?? [{ value: me.id, name: me.name }],
			none: "Nobody",
		},
	];
	return (
		<FormDialog
			title="New company"
			discardTitle="Discard this company?"
			onOpen={create.reset}
			trigger={
				<Button>
					<Plus aria-hidden />
					New company
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={fields}
					values={{ ...EMPTY_COMPANY, responsibleId: me.id }}
					submit="Add company"
					error={create.error}
					onSave={async ({ responsibleId, ...values }) => {
						const companyId = await create.mutateAsync({
							...toCompanyRequest(values),
							responsibleId: responsibleId || null,
						});
						close();
						await navigate({ to: "/companies/$companyId", params: { companyId } });
					}}
				/>
			)}
		</FormDialog>
	);
}

export function ChangeCompanyDialog({ company }: { company: CrmCompaniesRow }) {
	const change = useChangeCompany();
	return (
		<FormDialog
			title="Change company"
			discardTitle="Discard the changes?"
			onOpen={change.reset}
			trigger={
				<Button variant="outline">
					<Pencil aria-hidden />
					Change
				</Button>
			}
		>
			{(close) => <ChangeCompany company={company} change={change} onClose={close} />}
		</FormDialog>
	);
}

type ChangeProps = {
	company: CrmCompaniesRow;
	change: ReturnType<typeof useChangeCompany>;
	onClose: () => void;
};

function ChangeCompany({ company, change, onClose }: ChangeProps) {
	const { opened, loading, load } = useOpened(company, useReadCompany(company.id));
	const values = companyValues(opened);
	return (
		<DialogForm
			// Newer data starts the form again.
			key={opened.rowVersion}
			fields={useCompanyFields(values)}
			values={values}
			submit="Save"
			error={change.error}
			notice={
				isStale(change.error) && (
					<StaleNotice loading={loading} onLoad={async () => (await load()) && change.reset()} />
				)
			}
			onSave={async (typed) => {
				const { id, rowVersion } = opened;
				await change.mutateAsync({ ...toCompanyRequest(typed), id, rowVersion });
				onClose();
			}}
		/>
	);
}
