import { KeyRound } from "lucide-react";
import { DialogForm } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { Button } from "#/components/ui/button";
import { type NewKey, useCreateKey } from "#/features/profile/profileQueries";

type Props = { personId: string; onCreated: (key: NewKey) => void };

export function NewAgentKeyDialog({ personId, onCreated }: Props) {
	const create = useCreateKey(personId, onCreated);
	return (
		<FormDialog
			title="New key"
			discardTitle="Discard this key?"
			onOpen={create.reset}
			trigger={
				<Button variant="outline" size="sm">
					<KeyRound aria-hidden />
					New key
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={[
						{ name: "name", label: "Name" },
						{
							name: "access",
							label: "The agent may",
							options: [
								{ value: "read", name: "Only read" },
								{ value: "change", name: "Read, and make simple changes" },
							],
						},
						{
							name: "days",
							label: "Valid for",
							options: ["30", "90", "365"].map((days) => ({ value: days, name: `${days} days` })),
						},
					]}
					values={{ name: "", access: "read", days: "90" }}
					submit="Create key"
					error={create.error}
					onSave={async ({ name, access, days }) => {
						await create.mutateAsync({ name, days: Number(days), readOnly: access === "read" });
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
