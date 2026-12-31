import { ChevronDown } from "lucide-react";
import type { Option } from "#/components/fields/SelectField";

type Props = {
	label: string;
	value: string | undefined;
	options: Option[];
	onChange: (value: string | undefined) => void;
};

/** A filter with known values. The select of the browser also works well on a phone. */
export function FilterSelect({ label, value, options, onChange }: Props) {
	return (
		<label className="relative flex items-center gap-2 max-sm:w-full">
			<span className="text-muted-foreground max-sm:w-20">{label}</span>
			<select
				value={value ?? ""}
				onChange={({ target }) => onChange(target.value || undefined)}
				className="h-8 min-w-28 appearance-none rounded-lg border border-input bg-card pr-7 pl-2.5 max-sm:flex-1 sm:max-w-48 text-[1rem] md:text-sm"
			>
				<option value="">All</option>
				{options.map(({ value, name }) => (
					<option key={value} value={value}>
						{name}
					</option>
				))}
			</select>
			<ChevronDown
				className="pointer-events-none absolute right-2 size-3.5 text-muted-foreground"
				aria-hidden
			/>
		</label>
	);
}
