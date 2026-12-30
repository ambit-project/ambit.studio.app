import { useQuery } from "@tanstack/react-query";
import { useId, useState } from "react";
import { DataState } from "#/components/data/DataState";
import { Page } from "#/components/layout/Page";
import { Section } from "#/components/layout/Section";
import { DayInput } from "#/components/moments/DayInput";
import { dayText, readDay, today } from "#/components/moments/days";
import { byCurrency } from "#/features/billing/receivables/ages";
import { ReceivableCards, ReceivableTable } from "#/features/billing/receivables/ReceivableList";
import { receivablesQuery } from "#/features/billing/receivables/receivableQueries";

type Props = { day: string | undefined; onDay: (day: string | undefined) => void };

export function ReceivablesPage({ day, onDay }: Props) {
	const receivables = useQuery(receivablesQuery(day));
	return (
		<Page title="Receivables" card>
			<DayChoice
				day={day ?? today()}
				onDay={(next) => onDay(next === today() ? undefined : next)}
			/>
			<DataState
				query={receivables}
				isEmpty={(rows) => rows.length === 0}
				empty={<p>Everything was paid on this day.</p>}
			>
				{(rows) => (
					<div className="grid gap-4" aria-busy={receivables.isPlaceholderData}>
						{byCurrency(rows).map(({ currency, items }) => (
							<Section key={currency} title={currency}>
								<ReceivableTable rows={items} currency={currency} />
								<ReceivableCards rows={items} currency={currency} />
							</Section>
						))}
					</div>
				)}
			</DataState>
		</Page>
	);
}

/** Changes the page only when the day can be read, so half of a date does nothing. */
function DayChoice({ day, onDay }: { day: string; onDay: (day: string) => void }) {
	const id = useId();
	const [shown, setShown] = useState(day);
	const [typed, setTyped] = useState(dayText(day));
	// The Back button changes the day too.
	if (shown !== day) {
		setShown(day);
		if (readDay(typed) !== day) {
			setTyped(dayText(day));
		}
	}
	const wrong = !readDay(typed);
	return (
		<div className="flex flex-wrap items-center gap-x-3 gap-y-1">
			<label htmlFor={id} className="text-muted-foreground">
				As of
			</label>
			<div className="w-44">
				<DayInput
					id={id}
					label="As of"
					value={typed}
					aria-invalid={wrong}
					aria-describedby={`${id}-help`}
					onChange={(text) => {
						setTyped(text);
						const read = readDay(text);
						if (read && read !== day) {
							onDay(read);
						}
					}}
				/>
			</div>
			<p id={`${id}-help`} role="status" className={wrong ? "text-destructive" : "sr-only"}>
				{wrong ? "Enter a day like 30 Dec 2026." : `Shown for ${dayText(day)}`}
			</p>
		</div>
	);
}
