import { SearchChoice } from "#/components/fields/SearchChoice";
import type { FieldControl } from "#/components/forms/DialogForm";
import { clientChoiceQuery } from "#/features/projects/projectQueries";

export function ClientChoice({ name, label, error, onChange }: FieldControl) {
	return (
		<SearchChoice
			name={name}
			label={label}
			error={error}
			hint="A company becomes a client with its first won lead."
			placeholder="Name of the client"
			query={clientChoiceQuery}
			nameOf={(client) => client.name}
			onChoose={(client) => onChange(client?.id ?? "")}
		>
			{(client) => <span className="wrap-anywhere">{client.name}</span>}
		</SearchChoice>
	);
}
