import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { KeyRound } from "lucide-react";
import { useState } from "react";
import type { AccountResponse } from "#/api/generated/gateway/models";
import { DataState } from "#/components/data/DataState";
import { dayAndTime } from "#/components/data/dates";
import { StatusMark } from "#/components/data/StatusMark";
import { Table } from "#/components/data/Table";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Avatar, pictureOf } from "#/components/people/Avatar";
import { Button } from "#/components/ui/button";
import { Input } from "#/components/ui/input";
import { type AccountAction, AccountActions } from "#/features/accounts/AccountActions";
import { ChangeAccountDialog, NewAccountDialog } from "#/features/accounts/AccountDialogs";
import {
	accountsQuery,
	useBlockAccount,
	useGiveTemporaryPassword,
	useUnblockAccount,
} from "#/features/accounts/accountQueries";
import { type AccountFilters, filterAccounts } from "#/features/accounts/filterAccounts";
import { type NewPassword, TemporaryPassword } from "#/features/accounts/TemporaryPassword";
import { roleNames } from "#/features/auth/roles";

type Props = { filters: AccountFilters; onFilter: (change: AccountFilters) => void };

type Chosen = { action: AccountAction; account: AccountResponse };

export function AccountsPage({ filters, onFilter }: Props) {
	const accounts = useQuery(accountsQuery);
	const [chosen, setChosen] = useState<Chosen>();
	const [password, setPassword] = useState<NewPassword>();
	const block = useBlockAccount();
	const unblock = useUnblockAccount();
	const give = useGiveTemporaryPassword();
	const failed = block.error ?? unblock.error ?? give.error;

	const choose = (account: AccountResponse, action: AccountAction) => {
		block.reset();
		unblock.reset();
		give.reset();
		if (action === "unblock") {
			unblock.mutate(account);
		} else {
			setChosen({ account, action });
		}
	};

	return (
		<Page title="Accounts" narrow actions={<NewAccountDialog onCreated={setPassword} />}>
			{failed && <ErrorAlert error={failed} />}
			<search className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<Input
					type="search"
					aria-label="Search by name or login"
					placeholder="Name or login"
					className="max-w-72"
					value={filters.search ?? ""}
					onChange={(event) => onFilter({ search: event.target.value || undefined })}
				/>
				<FilterSelect
					label="Status"
					value={filters.status}
					options={[
						{ value: "active", name: "Active" },
						{ value: "blocked", name: "Blocked" },
					]}
					onChange={(status) => onFilter({ status: status as AccountFilters["status"] })}
				/>
			</search>
			<Panel>
				<DataState
					query={{ ...accounts, data: accounts.data && filterAccounts(accounts.data, filters) }}
					isEmpty={(items) => items.length === 0}
					empty={
						<div className="flex flex-wrap items-center gap-x-4 gap-y-3">
							<p>No accounts match these filters.</p>
							<Button
								variant="outline"
								onClick={() => onFilter({ search: undefined, status: undefined })}
							>
								Clear filters
							</Button>
						</div>
					}
				>
					{(items) => (
						<>
							<AccountTable accounts={items} onAction={choose} />
							<AccountCards accounts={items} onAction={choose} />
						</>
					)}
				</DataState>
			</Panel>
			{chosen?.action === "change" && (
				<ChangeAccountDialog account={chosen.account} onClose={() => setChosen(undefined)} />
			)}
			<ConfirmDialog
				open={chosen?.action === "block"}
				title={`Block ${chosen?.account.name}?`}
				keep="Keep active"
				confirm="Block"
				onKeep={() => setChosen(undefined)}
				onConfirm={() => {
					setChosen(undefined);
					if (chosen) {
						block.mutate(chosen.account);
					}
				}}
			>
				This person will be signed out at once, and will not be able to sign in.
			</ConfirmDialog>
			<ConfirmDialog
				open={chosen?.action === "password"}
				title={`New password for ${chosen?.account.name}?`}
				keep="Keep the current one"
				confirm="Give a temporary password"
				ordinary
				onKeep={() => setChosen(undefined)}
				onConfirm={() => {
					setChosen(undefined);
					if (chosen) {
						give.mutate(chosen.account, {
							onSuccess: ({ temporaryPassword }) =>
								setPassword({ name: chosen.account.name, password: temporaryPassword }),
						});
					}
				}}
			>
				The current password will stop working, and this person will be signed out.
			</ConfirmDialog>
			<TemporaryPassword shown={password} onClose={() => setPassword(undefined)} />
		</Page>
	);
}

type ListProps = {
	accounts: AccountResponse[];
	onAction: (account: AccountResponse, action: AccountAction) => void;
};

function AccountTable({ accounts, onAction }: ListProps) {
	return (
		<Table
			label="Accounts"
			head={[
				"Name",
				"Login",
				"Roles",
				"Status",
				"Last sign-in",
				{ name: "Actions", className: "w-20" },
			]}
		>
			{accounts.map((account) => (
				<tr key={account.id}>
					<td className="font-medium wrap-anywhere">
						<PersonLink account={account} />
					</td>
					<td className="wrap-anywhere">{account.login}</td>
					<td>{roleNames(account.roles)}</td>
					<td>
						<AccountStatus account={account} />
					</td>
					<td className="font-mono text-xs whitespace-nowrap">
						<LastSignIn account={account} />
					</td>
					<td>
						<AccountActions account={account} onAction={(action) => onAction(account, action)} />
					</td>
				</tr>
			))}
		</Table>
	);
}

function AccountCards({ accounts, onAction }: ListProps) {
	return (
		<ul aria-label="Accounts" className="md:hidden">
			{accounts.map((account) => (
				<li key={account.id} className="flex items-start gap-2 border-b py-2.5 last:border-b-0">
					<div className="grid min-w-0 flex-1 gap-0.5">
						<span className="font-medium wrap-anywhere">
							<PersonLink account={account} />
						</span>
						<span className="wrap-anywhere text-muted-foreground">{account.login}</span>
						<span>{roleNames(account.roles)}</span>
						<AccountStatus account={account} />
					</div>
					<AccountActions account={account} onAction={(action) => onAction(account, action)} />
				</li>
			))}
		</ul>
	);
}

function PersonLink({ account: { id, name, avatar } }: { account: AccountResponse }) {
	return (
		<Link
			to="/profile/$personId"
			params={{ personId: id }}
			className="inline-flex items-center gap-2 underline-offset-4 hover:underline"
		>
			<Avatar name={name} size="small" picture={pictureOf(avatar)} />
			{name}
		</Link>
	);
}

function AccountStatus({
	account: { isActive, mustChangePassword },
}: {
	account: AccountResponse;
}) {
	return (
		<span className="inline-flex flex-wrap items-center gap-x-3">
			<StatusMark tone={isActive ? "success" : "neutral"}>
				{isActive ? "Active" : "Blocked"}
			</StatusMark>
			{mustChangePassword && (
				<span className="inline-flex items-center gap-1 text-warning-strong">
					<KeyRound className="size-3.5" aria-hidden />
					Temporary password
				</span>
			)}
		</span>
	);
}

function LastSignIn({ account: { lastSignInAt } }: { account: AccountResponse }) {
	return lastSignInAt ? (
		<time dateTime={lastSignInAt}>{dayAndTime(lastSignInAt)}</time>
	) : (
		<span className="text-muted-foreground">Never</span>
	);
}
