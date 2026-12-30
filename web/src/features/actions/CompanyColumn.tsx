import { useQuery } from "@tanstack/react-query";
import { cn } from "cn";
import { type ReactNode, useState } from "react";
import { DataState } from "#/components/data/DataState";
import { Section } from "#/components/layout/Section";
import { SearchField } from "#/components/lists/SearchField";
import { companiesQuery, useRememberCompany } from "#/features/actions/actionQueries";

type Props = {
	chosen: string | undefined;
	/** Nothing for all companies. */
	onChoose: (companyId: string | undefined) => void;
};

/** With which company to work now. The recent ones need only one click. */
export function CompanyColumn({ chosen, onChoose }: Props) {
	const [text, setText] = useState<string>();
	const companies = useQuery(companiesQuery(text));
	const remember = useRememberCompany();
	return (
		<Section title="Company">
			<div className="grid gap-3">
				<SearchField label="Name or tax no." value={text} maxLength={200} full onSearch={setText} />
				<div className="-mx-2 grid">
					{!text && (
						<Choice chosen={!chosen} onChoose={() => onChoose(undefined)}>
							All companies
						</Choice>
					)}
					<DataState
						query={companies}
						isEmpty={(items) => items.length === 0}
						empty={
							<p className="px-2 pt-2 text-muted-foreground">
								{text ? "Nothing was found." : "Companies you work with will be here."}
							</p>
						}
					>
						{(items) => (
							<>
								<h3 className="px-2 pt-3 pb-1 text-xs text-muted-foreground">
									{text ? "Found" : "Recent"}
								</h3>
								<ul aria-label={text ? "Found companies" : "Recent companies"} className="grid">
									{items.map(({ id, name, taxId }) => (
										<li key={id}>
											<Choice
												chosen={id === chosen}
												onChoose={() => {
													remember.mutate(id);
													setText(undefined);
													onChoose(id);
												}}
											>
												{name}
												{text && taxId && (
													<span className="block font-mono text-xs opacity-80">{taxId}</span>
												)}
											</Choice>
										</li>
									))}
								</ul>
							</>
						)}
					</DataState>
				</div>
			</div>
		</Section>
	);
}

type ChoiceProps = { chosen: boolean; onChoose: () => void; children: ReactNode };

function Choice({ chosen, onChoose, children }: ChoiceProps) {
	return (
		<button
			type="button"
			aria-pressed={chosen}
			onClick={onChoose}
			className={cn(
				"w-full rounded-md px-2 py-1.5 text-left wrap-anywhere max-md:py-2.5",
				chosen ? "bg-primary font-semibold text-primary-foreground" : "hover:bg-accent",
			)}
		>
			{children}
		</button>
	);
}
