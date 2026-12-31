import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { useState } from "react";
import type { ApiKeyResponse, ApiKeyState } from "#/api/generated/gateway/models";
import { DataState } from "#/components/data/DataState";
import { day, dayAndTime } from "#/components/data/dates";
import { StatusMark } from "#/components/data/StatusMark";
import { Table } from "#/components/data/Table";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { SecretDialog } from "#/components/forms/SecretDialog";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Button } from "#/components/ui/button";
import { apiKeysQuery, type NewKey, useRevokeApiKey } from "#/features/api-keys/apiKeyQueries";
import { NewApiKeyDialog } from "#/features/api-keys/NewApiKeyDialog";

const STATES = {
	active: { name: "Active", tone: "success" },
	blocked: { name: "Blocked", tone: "warning" },
	expired: { name: "Expired", tone: "neutral" },
	revoked: { name: "Revoked", tone: "neutral" },
} as const satisfies Record<ApiKeyState, unknown>;

export function ApiKeysPage() {
	const keys = useQuery(apiKeysQuery);
	const revoke = useRevokeApiKey();
	const [shown, setShown] = useState<NewKey>();
	const [chosen, setChosen] = useState<ApiKeyResponse>();

	const choose = (key: ApiKeyResponse) => {
		revoke.reset();
		setChosen(key);
	};

	return (
		<Page title="API keys" narrow actions={<NewApiKeyDialog onCreated={setShown} />}>
			{revoke.error && <ErrorAlert error={revoke.error} />}
			<p className="text-muted-foreground">
				A program with a key can load the API again after a change in the database, and nothing
				else. A key is blocked when the person who made it is blocked or may not manage keys any
				more.
			</p>
			<Panel>
				<DataState query={keys} isEmpty={(items) => items.length === 0} empty="There are no keys.">
					{(items) => (
						<>
							<KeyTable keys={items} onRevoke={choose} />
							<KeyCards keys={items} onRevoke={choose} />
						</>
					)}
				</DataState>
			</Panel>
			<ConfirmDialog
				open={chosen !== undefined}
				title={`Revoke ${chosen?.name}?`}
				keep="Keep the key"
				confirm="Revoke"
				onKeep={() => setChosen(undefined)}
				onConfirm={() => {
					setChosen(undefined);
					if (chosen) {
						revoke.mutate(chosen.id);
					}
				}}
			>
				Programs that use this key will be refused at once. It cannot be undone.
			</ConfirmDialog>
			<SecretDialog title="New key" secret={shown?.key} copied onClose={() => setShown(undefined)}>
				Save the key of <strong>{shown?.name}</strong> now, as a secret of the program that will use
				it. It will not be shown again.
			</SecretDialog>
		</Page>
	);
}

type ListProps = { keys: ApiKeyResponse[]; onRevoke: (key: ApiKeyResponse) => void };

function KeyTable({ keys, onRevoke }: ListProps) {
	return (
		<Table
			label="API keys"
			head={[
				"Name",
				"Key",
				"Status",
				"Created",
				"Valid until",
				"Last used",
				{ name: "Actions", className: "w-24" },
			]}
		>
			{keys.map((key) => (
				<tr key={key.id}>
					<td className="font-medium wrap-anywhere">{key.name}</td>
					<td className="font-mono text-xs whitespace-nowrap">{key.beginning}…</td>
					<td>
						<KeyStatus state={key.state} />
					</td>
					<td>
						<Creator apiKey={key} />
					</td>
					<td className="font-mono text-xs whitespace-nowrap">
						<time dateTime={key.validUntil}>{day(key.validUntil)}</time>
					</td>
					<td className="font-mono text-xs whitespace-nowrap">
						<LastUsed apiKey={key} />
					</td>
					<td>
						<RevokeButton apiKey={key} onRevoke={onRevoke} />
					</td>
				</tr>
			))}
		</Table>
	);
}

function KeyCards({ keys, onRevoke }: ListProps) {
	return (
		<ul aria-label="API keys" className="md:hidden">
			{keys.map((key) => (
				<li key={key.id} className="flex items-start gap-2 border-b py-2.5 last:border-b-0">
					<div className="grid min-w-0 flex-1 justify-items-start gap-0.5">
						<span className="font-medium wrap-anywhere">{key.name}</span>
						<span className="font-mono text-xs">{key.beginning}…</span>
						<KeyStatus state={key.state} />
						<Creator apiKey={key} />
						<span>
							Valid until <time dateTime={key.validUntil}>{day(key.validUntil)}</time>
						</span>
						<span>
							Last used: <LastUsed apiKey={key} />
						</span>
					</div>
					<RevokeButton apiKey={key} onRevoke={onRevoke} />
				</li>
			))}
		</ul>
	);
}

const KeyStatus = ({ state }: { state: ApiKeyState }) => (
	<StatusMark tone={STATES[state].tone}>{STATES[state].name}</StatusMark>
);

function Creator({ apiKey }: { apiKey: ApiKeyResponse }) {
	return (
		<span>
			<Link
				to="/profile/$personId"
				params={{ personId: apiKey.createdBy }}
				className="wrap-anywhere underline-offset-4 hover:underline"
			>
				{apiKey.createdByName}
			</Link>
			<time dateTime={apiKey.createdAt} className="block font-mono text-xs text-muted-foreground">
				{day(apiKey.createdAt)}
			</time>
		</span>
	);
}

function LastUsed({ apiKey: { lastUsedAt } }: { apiKey: ApiKeyResponse }) {
	return lastUsedAt ? (
		<time dateTime={lastUsedAt}>{dayAndTime(lastUsedAt)}</time>
	) : (
		<span className="text-muted-foreground">Never</span>
	);
}

/** Also for a blocked key, which would work again together with its person. */
function RevokeButton({
	apiKey,
	onRevoke,
}: {
	apiKey: ApiKeyResponse;
	onRevoke: ListProps["onRevoke"];
}) {
	return (
		(apiKey.state === "active" || apiKey.state === "blocked") && (
			<Button
				variant="outline"
				size="sm"
				aria-label={`Revoke ${apiKey.name}`}
				onClick={() => onRevoke(apiKey)}
			>
				Revoke
			</Button>
		)
	);
}
