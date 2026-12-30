import { X } from "lucide-react";
import { useState } from "react";
import { Field } from "#/components/fields/Field";
import type { FieldControl } from "#/components/forms/DialogForm";
import { useMarkTyped } from "#/components/forms/FormDialog";
import { DayInput } from "#/components/moments/DayInput";
import { dayText, readDay } from "#/components/moments/days";
import { TimeInput } from "#/components/moments/TimeInput";
import { readTime } from "#/components/moments/times";
import { Button } from "#/components/ui/button";

export const NO_DAY = "no day";
const NO_TIME = "no time";

/** Says what is missing. An empty field is right here, and the database knows which ones are needed. */
export const checkMoment = (value: string) =>
	value === NO_DAY
		? "Enter a day like 30 Dec 2026."
		: value === NO_TIME
			? "Enter a time like 09:30."
			: undefined;

function toValue(day: string, time: string) {
	if (!day.trim() && !time.trim()) {
		return "";
	}
	const [readable, clock] = [readDay(day), readTime(time)];
	return !readable ? NO_DAY : !clock ? NO_TIME : `${readable}T${clock}`;
}

type Props = FieldControl & {
	/** It may stay empty, and then it can be cleared at once. */
	optional?: boolean;
	/** The day to take when only a time was chosen, e.g. the day on which something starts. */
	usualDay?: () => string | undefined;
};

/** A day and a time next to each other. Its value is like 2026-12-30T09:00. */
export function MomentField({ name, label, value, error, onChange, optional, usualDay }: Props) {
	const [first = "", clock = ""] = checkMoment(value) ? [] : value.split("T");
	const [day, setDay] = useState(first && dayText(first));
	const [time, setTime] = useState(clock);
	const markTyped = useMarkTyped();

	const change = (nextDay: string, nextTime: string) => {
		setDay(nextDay);
		setTime(nextTime);
		onChange(toValue(nextDay, nextTime));
	};
	return (
		<Field label={label} error={error}>
			{(control) => (
				<>
					<DayInput
						{...control}
						name={name}
						label={label}
						value={day}
						onChange={(typed) => change(typed, time)}
					/>
					<div className="w-28 shrink-0">
						<TimeInput
							aria-label={`${label}, time`}
							aria-invalid={control["aria-invalid"]}
							aria-describedby={control["aria-describedby"]}
							label={label}
							value={time}
							onChange={(typed) => {
								const usual = !day && readTime(typed) ? usualDay?.() : undefined;
								change(usual ? dayText(usual) : day, typed);
							}}
						/>
					</div>
					{optional && (day || time) && (
						<Button
							variant="ghost"
							size="icon"
							aria-label={`Clear: ${label}`}
							onClick={({ currentTarget }) => {
								// The button goes away.
								currentTarget.parentElement?.querySelector("input")?.focus();
								change("", "");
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
