import { KeyRound } from "lucide-react";
import { DialogForm } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { Button } from "#/components/ui/button";
import { type NewKey, useCreateApiKey } from "#/features/api-keys/apiKeyQueries";

export function NewApiKeyDialog({ onCreated }: { onCreated: (key: NewKey) => void }) {
	const create = useCreateApiKey(onCreated);
	return (
		<FormDialog
			title="New key"
			discardTitle="Discard this key?"
			onOpen={create.reset}
			trigger={
				<Button>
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
							name: "days",
							label: "Valid for",
							options: ["30", "90", "365"].map((days) => ({ value: days, name: `${days} days` })),
						},
					]}
					values={{ name: "", days: "90" }}
					submit="Create key"
					error={create.error}
					onSave={async ({ name, days }) => {
						await create.mutateAsync({ name, days: Number(days) });
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
