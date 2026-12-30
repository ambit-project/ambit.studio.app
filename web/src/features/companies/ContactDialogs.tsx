import { UserPlus } from "lucide-react";
import { isStale } from "#/api/ApiError";
import type { CrmContactsRow } from "#/api/generated/crm/models";
import { DialogForm, type FormField } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { useOpened } from "#/components/forms/useOpened";
import { StaleNotice } from "#/components/messages/StaleNotice";
import { Button } from "#/components/ui/button";
import {
	readContact,
	useChangeContact,
	useCreateContact,
} from "#/features/companies/contactQueries";

const FIELDS: FormField<"name" | "position" | "phone" | "email">[] = [
	{ name: "name", label: "Name" },
	{ name: "position", label: "Position" },
	{ name: "phone", label: "Phone", type: "tel" },
	{ name: "email", label: "Email", type: "email" },
];

export function NewContactDialog({ companyId }: { companyId: string }) {
	const create = useCreateContact();
	return (
		<FormDialog
			title="New contact"
			discardTitle="Discard this contact?"
			onOpen={create.reset}
			trigger={
				<Button variant="outline">
					<UserPlus aria-hidden />
					New contact
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={FIELDS}
					values={{ name: "", position: "", phone: "", email: "" }}
					submit="Add contact"
					error={create.error}
					onSave={async (values) => {
						await create.mutateAsync({ ...values, companyId });
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}

type Props = { contact: CrmContactsRow; onClose: () => void };

export function ChangeContactDialog({ contact, onClose }: Props) {
	const change = useChangeContact();
	const { opened, loading, load } = useOpened(contact, () => readContact(contact.id));
	const { id, name, position, phone, email, rowVersion } = opened;
	return (
		<FormDialog
			title={`Change ${contact.name}`}
			discardTitle="Discard the changes?"
			onOpen={() => {}}
			onClose={onClose}
		>
			{(close) => (
				<DialogForm
					// Newer data starts the form again.
					key={rowVersion}
					fields={FIELDS}
					values={{ name, position: position ?? "", phone: phone ?? "", email: email ?? "" }}
					submit="Save"
					error={change.error}
					notice={
						isStale(change.error) && (
							<StaleNotice
								loading={loading}
								onLoad={async () => (await load()) && change.reset()}
							/>
						)
					}
					onSave={async (values) => {
						await change.mutateAsync({ ...values, id, rowVersion });
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
