import { useId, useState } from "react";
import { DayInput } from "#/components/moments/DayInput";
import { dayText, readDay } from "#/components/moments/days";

type Props = {
	label: string;
	value: string | undefined;
	onChange: (day: string | undefined) => void;
};

/** A day as a filter. Half of a date changes nothing, and an empty field takes the filter away. */
export function FilterDay({ label, value, onChange }: Props) {
	const id = useId();
	const [shown, setShown] = useState(value);
	const [typed, setTyped] = useState(value ? dayText(value) : "");
	// The Back button and "Clear filters" change the day too.
	if (shown !== value) {
		setShown(value);
		if (readDay(typed) !== value) {
			setTyped(value ? dayText(value) : "");
		}
	}
	const wrong = typed.trim() !== "" && !readDay(typed);
	return (
		<div className="flex flex-wrap items-center gap-x-2 gap-y-1 max-sm:w-full">
			<label htmlFor={id} className="text-muted-foreground max-sm:w-20">
				{label}
			</label>
			<div className="w-40 max-sm:flex-1">
				<DayInput
					id={id}
					label={label}
					// An example of a day would look like a filter that is on.
					placeholder="Any day"
					value={typed}
					aria-invalid={wrong}
					aria-describedby={wrong ? `${id}-help` : undefined}
					onChange={(text) => {
						setTyped(text);
						const day = readDay(text);
						if ((day || text.trim() === "") && day !== value) {
							onChange(day);
						}
					}}
				/>
			</div>
			{wrong && (
				<p id={`${id}-help`} role="status" className="text-destructive">
					Enter a day like 30 Dec 2026.
				</p>
			)}
		</div>
	);
}
