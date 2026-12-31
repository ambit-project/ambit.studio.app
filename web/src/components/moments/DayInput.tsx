import { CalendarDays } from "lucide-react";
import { type ComponentProps, useState } from "react";
import { useMarkTyped } from "#/components/forms/FormDialog";
import { Calendar, withinYears } from "#/components/moments/Calendar";
import { dayText, readDay, today } from "#/components/moments/days";
import { PickerInput } from "#/components/moments/PickerInput";
import { Button } from "#/components/ui/button";

type Props = Omit<ComponentProps<"input">, "value" | "onChange"> & {
	label: string;
	/** What is typed, so a wrong day is not lost. */
	value: string;
	onChange: (typed: string) => void;
};

/** A day to type, or to choose from a calendar. */
export function DayInput({ label, value, onChange, placeholder = "30 Dec 2026", ...input }: Props) {
	const [open, setOpen] = useState(false);
	const [active, setActive] = useState("");
	const markTyped = useMarkTyped();
	const day = readDay(value);

	const pick = (picked: string) => {
		onChange(dayText(picked));
		markTyped();
		setOpen(false);
	};
	return (
		<PickerInput
			{...input}
			placeholder={placeholder}
			icon={CalendarDays}
			opens={`Open calendar: ${label}`}
			popupName="Calendar"
			value={value}
			onChange={onChange}
			// Shows how a day typed in another way was understood.
			onBlur={() => day && onChange(dayText(day))}
			open={open}
			onOpen={(next) => {
				if (next) {
					setActive(withinYears(day ?? today()));
				}
				setOpen(next);
			}}
		>
			<Calendar active={active} onActive={setActive} selected={day} onPick={pick} />
			<Button
				variant="outline"
				size="sm"
				className="justify-self-end"
				onClick={() => pick(today())}
			>
				Today
			</Button>
		</PickerInput>
	);
}
