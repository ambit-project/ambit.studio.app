import { X } from "lucide-react";
import { useState } from "react";
import { Field } from "#/components/fields/Field";
import type { FieldControl } from "#/components/forms/DialogForm";
import { useMarkTyped } from "#/components/forms/FormDialog";
import { DayInput } from "#/components/moments/DayInput";
import { dayText, readDay } from "#/components/moments/days";
import { checkMoment, NO_DAY } from "#/components/moments/MomentField";
import { Button } from "#/components/ui/button";

/** A day that may stay empty. Its value is like 2026-12-30, and checkMoment says when it cannot be read. */
export function DayField({ name, label, value, error, onChange }: FieldControl) {
	const [day, setDay] = useState(value && !checkMoment(value) ? dayText(value) : "");
	const markTyped = useMarkTyped();
	const change = (typed: string) => {
		setDay(typed);
		onChange(typed.trim() ? (readDay(typed) ?? NO_DAY) : "");
	};
	return (
		<Field label={label} error={error}>
			{(control) => (
				<>
					<DayInput {...control} name={name} label={label} value={day} onChange={change} />
					{day && (
						<Button
							variant="ghost"
							size="icon"
							aria-label={`Clear: ${label}`}
							onClick={({ currentTarget }) => {
								// The button goes away.
								currentTarget.parentElement?.querySelector("input")?.focus();
								change("");
								markTyped();
							}}
						>
							<X aria-hidden />
						</Button>
					)}
				</>
			)}
		</Field>
	);
}
