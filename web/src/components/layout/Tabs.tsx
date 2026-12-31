import { Tabs as Base } from "@base-ui/react/tabs";
import type { ReactNode } from "react";

type Props<Value extends string> = {
	label: string;
	tabs: { name: string; value: Value; content: ReactNode }[];
	value: NoInfer<Value>;
	onChange: (value: Value) => void;
};

/** Parts of one page, of which one is visible. Only that one asks for its data. */
export function Tabs<Value extends string>({ label, tabs, value, onChange }: Props<Value>) {
	return (
		<Base.Root value={value} onValueChange={(next) => onChange(next as Value)}>
			<Base.List
				aria-label={label}
				activateOnFocus={false}
				className="mb-3 flex gap-1 overflow-x-auto border-b border-border"
			>
				{tabs.map(({ name, value }) => (
					<Base.Tab
						key={value}
						value={value}
						className="h-9 border-b-2 border-transparent px-3.5 font-medium text-muted-foreground outline-offset-[-3px] hover:text-foreground data-active:border-brand data-active:text-foreground max-md:h-11"
					>
						{name}
					</Base.Tab>
				))}
			</Base.List>
			{tabs.map(({ value, content }) => (
				<Base.Panel key={value} value={value} className="outline-offset-2">
					{content}
				</Base.Panel>
			))}
		</Base.Root>
	);
}
