import { Toggle } from "@base-ui/react/toggle";
import { ToggleGroup } from "@base-ui/react/toggle-group";
import { cn } from "cn";
import { Clock } from "lucide-react";
import { type ComponentProps, useId, useState } from "react";
import { useMarkTyped } from "#/components/forms/FormDialog";
import { PickerInput } from "#/components/moments/PickerInput";
import { HOURS, MINUTES, readTime } from "#/components/moments/times";

type Props = Omit<ComponentProps<"input">, "value" | "onChange"> & {
	label: string;
	/** What is typed, so a wrong time is not lost. */
	value: string;
	onChange: (typed: string) => void;
};

/** Hours when most people work. The others are dimmed. */
const isUsual = (hour: string) => hour >= "07" && hour <= "18";

/** A time to type, or to choose: first the hour, then the minutes, which close the window. */
export function TimeInput({ label, value, onChange, ...input }: Props) {
	const [open, setOpen] = useState(false);
	const markTyped = useMarkTyped();
	const time = readTime(value);
	const [hour, minute] = time?.split(":") ?? [];

	const pick = (picked: string) => {
		onChange(picked);
		markTyped();
	};
	return (
		<PickerInput
			{...input}
			placeholder="09:30"
			inputMode="numeric"
			icon={Clock}
			opens={`Choose a time: ${label}`}
			popupName="Time"
			value={value}
			onChange={onChange}
			onBlur={() => time && onChange(time)}
			open={open}
			onOpen={setOpen}
		>
			<Choices
				name="Hour"
				choices={HOURS}
				chosen={hour}
				isDim={(choice) => !isUsual(choice)}
				onPick={(chosen) => pick(`${chosen}:${minute ?? "00"}`)}
			/>
			<Choices
				name="Minutes"
				choices={MINUTES}
				chosen={minute}
				disabled={hour === undefined}
				before=":"
				onPick={(chosen) => {
					pick(`${hour}:${chosen}`);
					setOpen(false);
				}}
			/>
		</PickerInput>
	);
}

type ChoicesProps = {
	name: string;
	choices: string[];
	chosen: string | undefined;
	disabled?: boolean;
	before?: string;
	isDim?: (choice: string) => boolean;
	onPick: (choice: string) => void;
};

/** One stop of the Tab key. The arrows go to the other numbers. */
function Choices({ name, choices, chosen, disabled, before, isDim, onPick }: ChoicesProps) {
	const id = useId();
	return (
		<div className="grid gap-1 not-first:border-t not-first:pt-2">
			<p id={id} className="text-xs font-medium text-muted-foreground">
				{name}
			</p>
			<ToggleGroup
				aria-labelledby={id}
				value={chosen ? [chosen] : []}
				disabled={disabled}
				className="grid grid-cols-6 gap-1"
			>
				{choices.map((choice) => (
					<Toggle
						key={choice}
						value={choice}
						onClick={() => onPick(choice)}
						className={cn(
							"grid h-9 w-10 place-items-center rounded-lg font-mono text-sm transition-colors hover:bg-accent disabled:pointer-events-none disabled:opacity-50",
							isDim?.(choice) && "text-muted-foreground",
							"data-pressed:bg-primary data-pressed:font-medium data-pressed:text-primary-foreground data-pressed:hover:bg-primary-hover",
						)}
					>
						{before}
						{choice}
					</Toggle>
				))}
			</ToggleGroup>
		</div>
	);
}
