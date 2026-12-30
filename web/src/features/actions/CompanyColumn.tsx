import { useQuery } from "@tanstack/react-query";
import { useRef, useState } from "react";
import { DataState } from "#/components/data/DataState";
import { SearchChoice } from "#/components/fields/SearchChoice";
import { Section } from "#/components/layout/Section";
import { Button } from "#/components/ui/button";
import {
	companyChoiceQuery,
	companyQuery,
	useRememberCompany,
} from "#/features/actions/actionQueries";

type Props = {
	chosen: string | undefined;
	/** Nothing for all companies. */
	onChoose: (companyId: string | undefined) => void;
};

/** With which company to work now. After a choice there is its name, and a button to choose another one. */
export function CompanyColumn({ chosen, onChoose }: Props) {
	const [changing, setChanging] = useState(false);
	const remember = useRememberCompany();
	const column = useRef<HTMLDivElement>(null);
	const choose = (id: string | undefined) => {
		setChanging(false);
		onChoose(id);
	};
	return (
		<Section title="Company">
			<div ref={column} tabIndex={-1} className="grid gap-3 outline-none">
				{chosen && !changing ? (
					<>
						<Chosen companyId={chosen} />
						<div className="flex flex-wrap gap-2">
							<Button className="max-md:h-10" onClick={() => setChanging(true)}>
								Change
							</Button>
							<Button
								variant="outline"
								className="max-md:h-10"
								onClick={() => {
									choose(undefined);
									// The button goes away together with the company.
									column.current?.focus();
								}}
							>
								Show all
							</Button>
						</div>
					</>
				) : (
					<>
						<SearchChoice
							name="company"
							label="Find a company"
							placeholder="Name or tax no."
							query={companyChoiceQuery}
							nameOf={({ name }) => name}
							suggests="Your last ones, then the newest"
							startOpen={changing}
							onChoose={(company) => {
								if (company) {
									remember.mutate(company.id);
									choose(company.id);
								}
							}}
						>
							{({ name, taxId }) => (
								<span className="grid">
									<span className="font-semibold wrap-anywhere">{name}</span>
									{taxId && (
										<span className="font-mono text-xs text-muted-foreground">{taxId}</span>
									)}
								</span>
							)}
						</SearchChoice>
						{changing ? (
							<Button
								variant="outline"
								className="justify-self-start max-md:h-10"
								onClick={() => {
									setChanging(false);
									column.current?.focus();
								}}
							>
								Cancel
							</Button>
						) : (
							<p className="text-muted-foreground">Now you see all companies.</p>
						)}
					</>
				)}
			</div>
		</Section>
	);
}

function Chosen({ companyId }: { companyId: string }) {
	const company = useQuery(companyQuery(companyId));
	return (
		<DataState query={company}>
			{({ name, taxId }) => (
				<p className="grid">
					<strong className="wrap-anywhere">{name}</strong>
					{taxId && <span className="font-mono text-xs text-muted-foreground">{taxId}</span>}
				</p>
			)}
		</DataState>
	);
}
