import { useQuery } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { Pencil, Plus } from "lucide-react";
import { isStale } from "#/api/ApiError";
import type { CrmCompaniesRow } from "#/api/generated/crm/models";
import { salesPeopleQuery } from "#/api/peopleQueries";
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
import { choices, useDictionaries } from "#/features/companies/dictionaryQueries";

type Name =
	| "name"
	| "countryCode"
	| "taxId"
	| "industryCode"
	| "sizeCode"
	| "phone"
	| "email"
	| "website"
	| "address";

type Values = Record<Name, string>;

const EMPTY: Values = {
	name: "",
	countryCode: "PL",
	taxId: "",
	industryCode: "",
	sizeCode: "",
	phone: "",
	email: "",
	website: "",
	address: "",
};

function useFields(current: Values): FormField<Name>[] {
	const { countries, industries, sizes } = useDictionaries();
	const none = "Not known";
	return [
		{ name: "name", label: "Name" },
		{ name: "countryCode", label: "Country", options: choices(countries, current.countryCode) },
		{ name: "taxId", label: "Tax number" },
		{
			name: "industryCode",
			label: "Industry",
			options: choices(industries, current.industryCode),
			none,
		},
		{ name: "sizeCode", label: "Employees", options: choices(sizes, current.sizeCode), none },
		{ name: "phone", label: "Phone", type: "tel" },
		{ name: "email", label: "Email", type: "email" },
		{ name: "website", label: "Website" },
		{ name: "address", label: "Address" },
	];
}

/** A choice of nothing is no code, and not an empty one. */
const toRequest = ({ industryCode, sizeCode, ...values }: Values) => ({
	...values,
	industryCode: industryCode || null,
	sizeCode: sizeCode || null,
});

export function NewCompanyDialog() {
	const create = useCreateCompany();
	const navigate = useNavigate();
	const me = useMe();
	const canGive = useCan("leads.all");
	const people = useQuery({ ...salesPeopleQuery, enabled: canGive }).data;
	const fields: FormField<Name | "responsibleId">[] = [
		...useFields(EMPTY),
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
					values={{ ...EMPTY, responsibleId: me.id }}
					submit="Add company"
					error={create.error}
					onSave={async ({ responsibleId, ...values }) => {
						const companyId = await create.mutateAsync({
							...toRequest(values),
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
	const values = toValues(opened);
	return (
		<DialogForm
			// Newer data starts the form again.
			key={opened.rowVersion}
			fields={useFields(values)}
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
				await change.mutateAsync({ ...toRequest(typed), id, rowVersion });
				onClose();
			}}
		/>
	);
}

const toValues = (company: CrmCompaniesRow): Values => ({
	name: company.name,
	countryCode: company.countryCode,
	taxId: company.taxId ?? "",
	industryCode: company.industryCode ?? "",
	sizeCode: company.sizeCode ?? "",
	phone: company.phone ?? "",
	email: company.email ?? "",
	website: company.website ?? "",
	address: company.address ?? "",
});
