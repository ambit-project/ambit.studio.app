import { UserPlus } from "lucide-react";
import type { AccountResponse } from "#/api/generated/gateway/models";
import { FormDialog } from "#/components/forms/FormDialog";
import { Button } from "#/components/ui/button";
import { AccountForm } from "#/features/accounts/AccountForm";
import { useChangeAccount, useCreateAccount } from "#/features/accounts/accountQueries";
import type { NewPassword } from "#/features/accounts/TemporaryPassword";

export function NewAccountDialog({ onCreated }: { onCreated: (password: NewPassword) => void }) {
	const create = useCreateAccount();
	return (
		<FormDialog
			title="New account"
			discardTitle="Discard this account?"
			onOpen={create.reset}
			trigger={
				<Button>
					<UserPlus aria-hidden />
					New account
				</Button>
			}
		>
			{(close) => (
				<AccountForm
					values={{ login: "", name: "", roles: [] }}
					submit="Create account"
					error={create.error}
					onSave={async (values) => {
						const { temporaryPassword } = await create.mutateAsync(values);
						close();
						onCreated({ name: values.name, password: temporaryPassword });
					}}
				/>
			)}
		</FormDialog>
	);
}

type Props = { account: AccountResponse; onClose: () => void };

export function ChangeAccountDialog({ account, onClose }: Props) {
	const change = useChangeAccount(account.id);
	const { login, name, roles, rowVersion } = account;
	return (
		<FormDialog
			title={`Account of ${name}`}
			discardTitle="Discard the changes?"
			onOpen={() => {}}
			onClose={onClose}
		>
			{(close) => (
				<AccountForm
					values={{ login, name, roles }}
					submit="Save"
					error={change.error}
					onSave={async (values) => {
						await change.mutateAsync({ ...values, rowVersion });
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
