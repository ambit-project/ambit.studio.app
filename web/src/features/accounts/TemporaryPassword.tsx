import { SecretDialog } from "#/components/forms/SecretDialog";

export type NewPassword = { name: string; password: string };

export function TemporaryPassword({
	shown,
	onClose,
}: {
	shown: NewPassword | undefined;
	onClose: () => void;
}) {
	return (
		<SecretDialog title="Temporary password" secret={shown?.password} onClose={onClose}>
			Give it to <strong>{shown?.name}</strong> in person. It has to be changed after the first
			sign-in, and it will not be shown again.
		</SecretDialog>
	);
}
