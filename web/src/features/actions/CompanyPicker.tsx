import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { SearchChoice } from "#/components/fields/SearchChoice";
import { Button } from "#/components/ui/button";
import {
	companyChoiceQuery,
	recentCompaniesQuery,
	useRememberCompany,
} from "#/features/actions/actionQueries";

type Props = { chosen: string | undefined; onChoose: (companyId: string) => void };

/** With which company to work now. The recent ones need only one click. */
export function CompanyPicker({ chosen, onChoose }: Props) {
	const recent = useQuery(recentCompaniesQuery).data ?? [];
	const remember = useRememberCompany();
	const [choices, setChoices] = useState(0);
	const choose = (id: string) => {
		setChoices(choices + 1);
		remember.mutate(id);
		onChoose(id);
	};
	return (
		<div className="flex flex-wrap items-end gap-x-4 gap-y-2">
			<div className="w-full sm:w-80">
				<SearchChoice
					// Empty again after each choice. What was chosen is in the bar below.
					key={choices}
					name="company"
					label="Work with a company"
					placeholder="Name or tax number"
					query={companyChoiceQuery}
					nameOf={({ name }) => name}
					onChoose={(company) => company && choose(company.id)}
				>
					{({ name, taxId }) => (
						<span className="flex items-baseline justify-between gap-3">
							<span className="wrap-anywhere">{name}</span>
							<span className="font-mono text-xs text-muted-foreground">{taxId}</span>
						</span>
					)}
				</SearchChoice>
			</div>
			{recent.length > 0 && (
				<ul aria-label="Recent companies" className="flex min-w-0 flex-wrap gap-1.5">
					{recent.map(({ id, name }) => (
						<li key={id} className="min-w-0">
							<Button
								variant="outline"
								size="sm"
								className="max-w-56 max-md:h-10"
								title={name}
								aria-pressed={id === chosen}
								onClick={() => choose(id)}
							>
								<span className="truncate">{name}</span>
							</Button>
						</li>
					))}
				</ul>
			)}
		</div>
	);
}
