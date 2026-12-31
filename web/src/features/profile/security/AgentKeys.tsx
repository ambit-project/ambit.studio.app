import { useState } from "react";
import type { PersonalKeyResponse, ProfileResponse } from "#/api/generated/gateway/models";
import { day, dayAndTime } from "#/components/data/dates";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { SecretDialog } from "#/components/forms/SecretDialog";
import { Section } from "#/components/layout/Section";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Button } from "#/components/ui/button";
import { type NewKey, useRevokeKey } from "#/features/profile/profileQueries";
import { NewAgentKeyDialog } from "#/features/profile/security/NewAgentKeyDialog";

/** Keys with which an agent, such as Claude Code, works on behalf of the person. */
export function AgentKeys({ person, own }: { person: ProfileResponse; own: boolean }) {
	const revoke = useRevokeKey(person.id);
	const [shown, setShown] = useState<NewKey>();
	const [chosen, setChosen] = useState<PersonalKeyResponse>();
	const { keys } = person;
	return (
		<Section
			title="Keys for agents"
			action={own && <NewAgentKeyDialog personId={person.id} onCreated={setShown} />}
		>
			{revoke.error && <ErrorAlert error={revoke.error} />}
			{own && (
				<p className="text-muted-foreground">
					With a key, an agent such as Claude Code sees what you see and works on your behalf, at
					the address <code className="font-mono text-xs wrap-anywhere">{location.origin}/mcp</code>
					. What it reads goes to the provider of its model.
				</p>
			)}
			{keys.length === 0 ? (
				<p className="text-muted-foreground">There are no keys.</p>
			) : (
				<ul aria-label="Keys for agents" className="-my-2 divide-y">
					{keys.map((key) => (
						<KeyRow key={key.id} agentKey={key} onRevoke={() => setChosen(key)} />
					))}
				</ul>
			)}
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
				The agent that uses this key will be refused at once. It cannot be undone.
			</ConfirmDialog>
			<SecretDialog title="New key" secret={shown?.key} copied onClose={() => setShown(undefined)}>
				Save the key <strong>{shown?.name}</strong> now, in the settings of the agent. It sends the
				key in the header <code className="font-mono text-xs">Authorization: Bearer</code>. It will
				not be shown again.
			</SecretDialog>
		</Section>
	);
}

type RowProps = { agentKey: PersonalKeyResponse; onRevoke: () => void };

function KeyRow({
	agentKey: { name, beginning, isReadOnly, validUntil, lastUsedAt },
	onRevoke,
}: RowProps) {
	return (
		<li className="flex items-center justify-between gap-3 py-2">
			<div className="grid min-w-0 gap-0.5">
				<span className="flex flex-wrap items-baseline gap-x-2.5">
					<span className="font-medium wrap-anywhere">{name}</span>
					<span className="font-mono text-xs text-muted-foreground">{beginning}…</span>
					<span>{isReadOnly ? "Only reads" : "Reads and changes"}</span>
				</span>
				<span className="text-sm text-muted-foreground">
					Valid until <time dateTime={validUntil}>{day(validUntil)}</time>,{" "}
					{lastUsedAt ? (
						<>
							last used <time dateTime={lastUsedAt}>{dayAndTime(lastUsedAt)}</time>
						</>
					) : (
						"never used"
					)}
				</span>
			</div>
			<Button variant="outline" size="sm" aria-label={`Revoke ${name}`} onClick={onRevoke}>
				Revoke
			</Button>
		</li>
	);
}
