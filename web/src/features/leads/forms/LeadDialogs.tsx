import { useQuery } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { Pencil, Plus, UserRound } from "lucide-react";
import { isStale } from "#/api/ApiError";
import type { CrmLeadsRow } from "#/api/generated/crm/models";
import { salesPeopleQuery } from "#/api/peopleQueries";
import { toAmount } from "#/components/data/money";
import { DialogForm, type FormField } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { useOpened } from "#/components/forms/useOpened";
import { StaleNotice } from "#/components/messages/StaleNotice";
import { Button } from "#/components/ui/button";
import { useCan, useMe } from "#/features/auth/authQueries";
import { CompanyChoice } from "#/features/leads/forms/CompanyChoice";
import {
	useAssignLead,
	useChangeLead,
	useCreateLead,
	useReadLead,
} from "#/features/leads/leadQueries";

type Name = "companyId" | "title" | "estimatedValue" | "currencyCode" | "ownerId";

const COMPANY: FormField<Name> = {
	name: "companyId",
	label: "Company",
	render: (control) => <CompanyChoice {...control} />,
};

const ABOUT: FormField<"title" | "estimatedValue" | "currencyCode">[] = [
	{ name: "title", label: "Title" },
	{ name: "estimatedValue", label: "Net value", inputMode: "decimal" },
	{
		name: "currencyCode",
		label: "Currency",
		options: ["PLN", "EUR", "USD"].map((code) => ({ value: code, name: code })),
	},
];

/** On the page of a company there is nothing to choose. */
export function NewLeadDialog({ companyId }: { companyId?: string }) {
	const create = useCreateLead();
	const navigate = useNavigate();
	const me = useMe();
	const canGive = useCan("leads.all");
	const owners = useQuery({ ...salesPeopleQuery, enabled: canGive }).data;
	const fields: FormField<Name>[] = [...(companyId ? [] : [COMPANY]), ...ABOUT];
	if (canGive && owners) {
		fields.push({ name: "ownerId", label: "Owner", options: owners });
	}
	return (
		<FormDialog
			title="New lead"
			discardTitle="Discard this lead?"
			onOpen={create.reset}
			trigger={
				<Button variant={companyId ? "outline" : "default"}>
					<Plus aria-hidden />
					New lead
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={fields}
					values={{
						companyId: companyId ?? "",
						title: "",
						estimatedValue: "",
						currencyCode: "PLN",
						ownerId: me.id,
					}}
					submit="Add lead"
					error={create.error}
					onSave={async ({ estimatedValue, companyId, ...values }) => {
						const leadId = await create.mutateAsync({
							...values,
							companyId: companyId || null,
							estimatedValue: toAmount(estimatedValue),
						});
						close();
						await navigate({ to: "/leads/$leadId", params: { leadId } });
					}}
				/>
			)}
		</FormDialog>
	);
}

export function ChangeLeadDialog({ lead }: { lead: CrmLeadsRow }) {
	const change = useChangeLead();
	return (
		<FormDialog
			title="Change lead"
			discardTitle="Discard the changes?"
			onOpen={change.reset}
			trigger={
				<Button variant="outline">
					<Pencil aria-hidden />
					Change
				</Button>
			}
		>
			{(close) => <ChangeLead lead={lead} change={change} onClose={close} />}
		</FormDialog>
	);
}

type ChangeProps = {
	lead: CrmLeadsRow;
	change: ReturnType<typeof useChangeLead>;
	onClose: () => void;
};

function ChangeLead({ lead, change, onClose }: ChangeProps) {
	const read = useReadLead();
	const { opened, loading, load } = useOpened(lead, () => read(lead.id));
	const { id, rowVersion, title, estimatedValue, currencyCode } = opened;
	return (
		<DialogForm
			// Newer data starts the form again.
			key={rowVersion}
			fields={ABOUT}
			values={{ title, estimatedValue: String(estimatedValue), currencyCode }}
			submit="Save"
			error={change.error}
			notice={
				isStale(change.error) && (
					<StaleNotice loading={loading} onLoad={async () => (await load()) && change.reset()} />
				)
			}
			onSave={async (typed) => {
				await change.mutateAsync({
					...typed,
					id,
					rowVersion,
					estimatedValue: toAmount(typed.estimatedValue),
				});
				onClose();
			}}
		/>
	);
}

/** Only for a sales manager. */
export function AssignLeadDialog({ lead }: { lead: CrmLeadsRow }) {
	const assign = useAssignLead();
	const owners = useQuery(salesPeopleQuery).data ?? [];
	const isKnown = owners.some(({ value }) => value === lead.ownerId);
	return (
		<FormDialog
			title="Give to somebody else"
			discardTitle="Discard this choice?"
			onOpen={assign.reset}
			trigger={
				<Button variant="outline">
					<UserRound aria-hidden />
					Give
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={[
						{
							name: "ownerId",
							label: "Owner",
							// The present one may have lost the right to own leads.
							options: isKnown
								? owners
								: [{ value: lead.ownerId, name: lead.ownerName ?? "Unknown" }, ...owners],
						},
					]}
					values={{ ownerId: lead.ownerId }}
					submit="Give"
					error={assign.error}
					onSave={async ({ ownerId }) => {
						// After a refusal the page has the newest version, and so has the next try.
						await assign.mutateAsync({ id: lead.id, ownerId, rowVersion: lead.rowVersion });
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
