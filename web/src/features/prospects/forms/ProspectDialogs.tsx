import { useQuery } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { Plus } from "lucide-react";
import { isStale } from "#/api/ApiError";
import type { PresalesProspectsRow } from "#/api/generated/presales/models";
import { prospectPeopleQuery } from "#/api/peopleQueries";
import {
	EMPTY_COMPANY,
	toCompanyRequest,
	useCompanyFields,
} from "#/components/companies/companyFields";
import { SearchChoice } from "#/components/fields/SearchChoice";
import { TextAreaField } from "#/components/fields/TextAreaField";
import { DialogForm, type FieldControl, type FormField } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { useOpened } from "#/components/forms/useOpened";
import { StaleNotice } from "#/components/messages/StaleNotice";
import { Button } from "#/components/ui/button";
import {
	companyChoiceQuery,
	useAssignProspect,
	useAttachProspect,
	useChangeProspect,
	useConvertProspect,
	useCreateProspect,
	useReadProspect,
	useRejectProspect,
} from "#/features/prospects/prospectQueries";
import { TEMPERATURE_OPTIONS } from "#/features/prospects/prospects";

const longText = ({ onChange, ...control }: FieldControl) => (
	<TextAreaField
		key={control.name}
		{...control}
		rows={4}
		onChange={(event) => onChange(event.target.value)}
	/>
);

type AboutName = "name" | "temperature" | "taxId" | "website" | "note";

const ABOUT: FormField<AboutName>[] = [
	{ name: "name", label: "Company" },
	{ name: "temperature", label: "Hot or cold", options: TEMPERATURE_OPTIONS, none: "Choose" },
	{ name: "taxId", label: "Tax number (NIP)" },
	{ name: "website", label: "Website" },
	{ name: "note", label: "Note", render: longText },
];

const toRequest = ({ temperature, ...values }: Record<AboutName, string>) => ({
	...values,
	temperature: temperature || null,
});

export function NewProspectDialog() {
	const create = useCreateProspect();
	return (
		<FormDialog
			title="New prospect"
			discardTitle="Discard this prospect?"
			onOpen={create.reset}
			trigger={
				<Button>
					<Plus aria-hidden />
					New prospect
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={ABOUT}
					values={{ name: "", temperature: "", taxId: "", website: "", note: "" }}
					submit="Add prospect"
					error={create.error}
					// The list stays, because people add several of them one after another.
					onSave={async (values) => {
						await create.mutateAsync(toRequest(values));
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}

type Props = { prospect: PresalesProspectsRow; onClose: () => void };

/*
 * The windows below belong to the page and not to their buttons. When somebody else moves the prospect, the button goes
 * away, and the window with what was typed must not go with it.
 */

export function ChangeProspectDialog({ prospect, onClose }: Props) {
	const change = useChangeProspect();
	return (
		<ProspectDialog
			prospect={prospect}
			title="Change prospect"
			discardTitle="Discard the changes?"
			submit="Save"
			fields={ABOUT}
			valuesOf={({ name, temperature, taxId, website, note }) => ({
				name,
				temperature,
				taxId: taxId ?? "",
				website: website ?? "",
				note: note ?? "",
			})}
			saving={change}
			onSave={(values, key) => change.mutateAsync({ ...toRequest(values), ...key })}
			onClose={onClose}
		/>
	);
}

export function RejectProspectDialog({ prospect, onClose }: Props) {
	const reject = useRejectProspect();
	return (
		<ProspectDialog
			prospect={prospect}
			title="Reject prospect"
			discardTitle="Discard the reason?"
			submit="Reject"
			fields={[{ name: "reason", label: "Why", render: longText }]}
			valuesOf={() => ({ reason: "" })}
			saving={reject}
			onSave={(values, key) => reject.mutateAsync({ ...values, ...key })}
			onClose={onClose}
		/>
	);
}

export function AssignProspectDialog({ prospect, onClose }: Props) {
	const assign = useAssignProspect();
	const people = useQuery(prospectPeopleQuery).data ?? [];
	return (
		<ProspectDialog
			prospect={prospect}
			title="Assign prospect"
			discardTitle="Discard this choice?"
			submit="Assign"
			fields={[
				{
					name: "takerId",
					label: "Sales person",
					options: people.filter(({ canTake }) => canTake),
					none: "Choose",
				},
			]}
			valuesOf={({ takerId }) => ({ takerId: takerId ?? "" })}
			saving={assign}
			onSave={({ takerId }, key) => assign.mutateAsync({ takerId: takerId || null, ...key })}
			onClose={onClose}
		/>
	);
}

/** The whole form of a company, with what is already known. */
export function ConvertProspectDialog({ prospect, onClose }: Props) {
	const convert = useConvertProspect();
	const navigate = useNavigate();
	return (
		<ProspectDialog
			prospect={prospect}
			title="Add to companies"
			discardTitle="Discard this company?"
			submit="Add company"
			fields={useCompanyFields(EMPTY_COMPANY)}
			valuesOf={({ name, taxId, website }) => ({
				...EMPTY_COMPANY,
				name,
				taxId: taxId ?? "",
				website: website ?? "",
			})}
			saving={convert}
			onSave={async (values, key) => {
				const companyId = await convert.mutateAsync({ ...toCompanyRequest(values), ...key });
				await navigate({ to: "/companies/$companyId", params: { companyId } });
			}}
			onClose={onClose}
		/>
	);
}

export function AttachProspectDialog({ prospect, onClose }: Props) {
	const attach = useAttachProspect();
	const navigate = useNavigate();
	return (
		<ProspectDialog
			prospect={prospect}
			title="Link to a company"
			discardTitle="Discard this choice?"
			submit="Link"
			fields={[
				{
					name: "companyId",
					label: "Company",
					render: (control) => <CompanyChoice key="companyId" {...control} />,
				},
			]}
			valuesOf={() => ({ companyId: "" })}
			saving={attach}
			onSave={async ({ companyId }, key) => {
				await attach.mutateAsync({ companyId: companyId || null, ...key });
				await navigate({ to: "/companies/$companyId", params: { companyId } });
			}}
			onClose={onClose}
		/>
	);
}

function CompanyChoice({ name, label, error, onChange }: FieldControl) {
	return (
		<SearchChoice
			name={name}
			label={label}
			error={error}
			placeholder="Name or tax number"
			query={companyChoiceQuery}
			nameOf={(company) => company.name}
			onChoose={(company) => onChange(company?.id ?? "")}
		>
			{(company) => (
				<span className="flex flex-wrap justify-between gap-x-3">
					<span className="wrap-anywhere">{company.name}</span>
					<span className="font-mono text-xs text-muted-foreground">{company.taxId}</span>
				</span>
			)}
		</SearchChoice>
	);
}

type ProspectDialogProps<Name extends string> = Props & {
	title: string;
	discardTitle: string;
	submit: string;
	fields: FormField<Name>[];
	valuesOf: (prospect: PresalesProspectsRow) => Record<Name, string>;
	saving: { error: unknown; reset: () => void };
	onSave: (
		values: Record<Name, string>,
		key: Pick<PresalesProspectsRow, "id" | "rowVersion">,
	) => Promise<unknown>;
};

/** A window about the prospect as it was when the window opened. */
function ProspectDialog<Name extends string>({
	prospect,
	title,
	discardTitle,
	submit,
	fields,
	valuesOf,
	saving,
	onSave,
	onClose,
}: ProspectDialogProps<Name>) {
	const read = useReadProspect();
	const { opened, loading, load } = useOpened(prospect, () => read(prospect.id));
	const { id, rowVersion } = opened;
	return (
		<FormDialog title={title} discardTitle={discardTitle} onOpen={() => {}} onClose={onClose}>
			{(close) => (
				<DialogForm
					// Newer data starts the form again.
					key={rowVersion}
					fields={fields}
					values={valuesOf(opened)}
					submit={submit}
					error={saving.error}
					notice={
						isStale(saving.error) && (
							<StaleNotice
								loading={loading}
								onLoad={async () => (await load()) && saving.reset()}
							/>
						)
					}
					onSave={async (values) => {
						await onSave(values, { id, rowVersion });
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
