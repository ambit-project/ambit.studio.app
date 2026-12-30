import { SearchChoice } from "#/components/fields/SearchChoice";
import type { FieldControl } from "#/components/forms/DialogForm";
import { companyChoiceQuery } from "#/features/leads/leadQueries";

export function CompanyChoice({ name, label, error, onChange }: FieldControl) {
	return (
		<SearchChoice
			name={name}
			label={label}
			error={error}
			placeholder="Name or tax number"
			query={companyChoiceQuery}
			nameOf={(company) => company.name}
			onChoose={(company) => onChange(company?.id ?? "")}
		>
			{(company) => (
				<span className="flex items-baseline justify-between gap-3">
					<span className="wrap-anywhere">{company.name}</span>
					<span className="font-mono text-xs text-muted-foreground">{company.taxId}</span>
				</span>
			)}
		</SearchChoice>
	);
}
