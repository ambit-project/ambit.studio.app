import { KeyRound, Lock, LockOpen, Pencil } from "lucide-react";
import type { AccountResponse } from "#/api/generated/gateway/models";
import { ActionsMenu } from "#/components/layout/ActionsMenu";

export type AccountAction = "change" | "password" | "block" | "unblock";

type Props = { account: AccountResponse; onAction: (action: AccountAction) => void };

export function AccountActions({ account, onAction }: Props) {
	return (
		<ActionsMenu
			label={`Actions for ${account.name}`}
			actions={[
				{ name: "Change", icon: Pencil, onChoose: () => onAction("change") },
				{ name: "Temporary password", icon: KeyRound, onChoose: () => onAction("password") },
				account.isActive
					? { name: "Block", icon: Lock, onChoose: () => onAction("block") }
					: { name: "Unblock", icon: LockOpen, onChoose: () => onAction("unblock") },
			]}
		/>
	);
}
