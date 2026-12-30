import { useQuery } from "@tanstack/react-query";
import { Pencil, Trash2 } from "lucide-react";
import { useState } from "react";
import type { CrmContactsRow } from "#/api/generated/crm/models";
import { emailLink, phoneLink } from "#/components/data/ContactLinks";
import { DataState } from "#/components/data/DataState";
import { None } from "#/components/data/None";
import { Table } from "#/components/data/Table";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { ActionsMenu } from "#/components/layout/ActionsMenu";
import { Section } from "#/components/layout/Section";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { useCan } from "#/features/auth/authQueries";
import { ChangeContactDialog, NewContactDialog } from "#/features/contacts/ContactDialogs";
import { contactsQuery, useDeleteContact } from "#/features/contacts/contactQueries";

type Chosen = { action: "change" | "delete"; contact: CrmContactsRow };

type Props = {
	companyId: string;
	/** Cards also on a wide screen, where there is no room for a table. */
	narrow?: boolean;
};

export function CompanyContacts({ companyId, narrow }: Props) {
	const canManage = useCan("companies.manage");
	const contacts = useQuery(contactsQuery(companyId));
	const remove = useDeleteContact();
	const [chosen, setChosen] = useState<Chosen>();
	const close = () => setChosen(undefined);

	const actions = canManage
		? (contact: CrmContactsRow) => (
				<ActionsMenu
					label={`Actions for ${contact.name}`}
					actions={(
						[
							["Change", Pencil, "change"],
							["Delete", Trash2, "delete"],
						] as const
					).map(([name, icon, action]) => ({
						name,
						icon,
						onChoose: () => {
							remove.reset();
							setChosen({ action, contact });
						},
					}))}
				/>
			)
		: undefined;

	return (
		<Section title="Contacts" action={canManage && <NewContactDialog companyId={companyId} />}>
			{remove.error && (
				<div className="md:py-4">
					<ErrorAlert error={remove.error} />
				</div>
			)}
			<DataState
				query={contacts}
				isEmpty={({ items }) => items.length === 0}
				empty={<p>Nobody has been added yet.</p>}
			>
				{({ items }) => (
					<div>
						{!narrow && <ContactTable contacts={items} actions={actions} />}
						<ContactCards narrow={narrow} contacts={items} actions={actions} />
					</div>
				)}
			</DataState>
			{chosen?.action === "change" && (
				<ChangeContactDialog contact={chosen.contact} onClose={close} />
			)}
			<ConfirmDialog
				open={chosen?.action === "delete"}
				title={`Delete ${chosen?.contact.name}?`}
				keep="Keep"
				confirm="Delete"
				onKeep={close}
				onConfirm={() => {
					close();
					if (chosen) {
						remove.mutate(chosen.contact);
					}
				}}
			>
				This contact will disappear from the company. It cannot be undone.
			</ConfirmDialog>
		</Section>
	);
}

type ListProps = {
	contacts: CrmContactsRow[];
	/** Nothing for somebody who may only look. */
	actions: ((contact: CrmContactsRow) => React.ReactNode) | undefined;
};

function ContactTable({ contacts, actions }: ListProps) {
	return (
		<Table
			label="Contacts"
			head={[
				"Name",
				"Position",
				"Phone",
				"Email",
				...(actions ? [{ name: "Actions", className: "w-20" }] : []),
			]}
		>
			{contacts.map((contact) => (
				<tr key={contact.id}>
					<td className="font-semibold wrap-anywhere">{contact.name}</td>
					<td className="wrap-anywhere">{contact.position ?? <None />}</td>
					<td className="whitespace-nowrap">{phoneLink(contact.phone) ?? <None />}</td>
					<td className="wrap-anywhere">{emailLink(contact.email) ?? <None />}</td>
					{actions && <td>{actions(contact)}</td>}
				</tr>
			))}
		</Table>
	);
}

function ContactCards({ contacts, actions, narrow }: ListProps & { narrow?: boolean }) {
	return (
		<ul aria-label="Contacts" className={narrow ? undefined : "md:hidden"}>
			{contacts.map((contact) => (
				<li key={contact.id} className="flex items-start gap-2 border-b py-2.5 last:border-b-0">
					<div className="grid min-w-0 flex-1 justify-items-start gap-0.5">
						<span className="font-semibold wrap-anywhere">{contact.name}</span>
						{contact.position && (
							<span className="wrap-anywhere text-muted-foreground">{contact.position}</span>
						)}
						{phoneLink(contact.phone)}
						<span className="wrap-anywhere">{emailLink(contact.email)}</span>
					</div>
					{actions?.(contact)}
				</li>
			))}
		</ul>
	);
}
