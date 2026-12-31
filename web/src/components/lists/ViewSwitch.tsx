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
		<fieldset className="ml-auto flex gap-0.5 rounded-lg border bg-well p-0.5">
			<legend className="sr-only">{label}</legend>
			{views.map(({ name, icon: Icon, value: view }) => (
				<Button
					key={name}
					variant="ghost"
					size="sm"
					aria-pressed={view === value}
					className="h-6.5 text-muted-foreground aria-pressed:border-line aria-pressed:bg-elevated aria-pressed:text-foreground max-md:h-9"
					onClick={() => onChange(view)}
				>
					{Icon && <Icon aria-hidden />}
					{name}
				</Button>
			))}
		</fieldset>
	);
}
