import type { LucideIcon } from "lucide-react";
import { Button } from "#/components/ui/button";

type Props<Value> = {
	/** What is chosen, for a screen reader. */
	label?: string;
	views: readonly { name: string; icon?: LucideIcon; value: Value }[];
	value: NoInfer<Value>;
	onChange: (value: Value) => void;
};

/** The same data in another form, e.g. a board or a list. */
export function ViewSwitch<const Value>({ label = "View", views, value, onChange }: Props<Value>) {
	return (
		<fieldset className="ml-auto flex">
			<legend className="sr-only">{label}</legend>
			{views.map(({ name, icon: Icon, value: view }) => (
				<Button
					key={name}
					variant={view === value ? "default" : "outline"}
					aria-pressed={view === value}
					className="rounded-none first-of-type:rounded-l-lg last-of-type:rounded-r-lg"
					onClick={() => onChange(view)}
				>
					{Icon && <Icon aria-hidden />}
					{name}
				</Button>
			))}
		</fieldset>
	);
}
