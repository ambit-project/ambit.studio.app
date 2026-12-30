import type { ComponentProps } from "react";
import { Field, type FieldTexts } from "#/components/fields/Field";
import { CONTROL } from "#/components/ui/control";

export type Option = { value: string; name: string };

type Props = Omit<ComponentProps<"select">, "id" | "children"> &
	FieldTexts & {
		options: Option[];
		/** The name of the choice that means nothing. Without it something has to be chosen. */
		none?: string;
	};

/** The select of the browser, which also works well on a phone. */
export function SelectField({ label, hint, error, options, none, ...select }: Props) {
	return (
		<Field label={label} hint={hint} error={error}>
			{(control) => (
				<select {...select} {...control} className={CONTROL}>
					{none && <option value="">{none}</option>}
					{options.map(({ value, name }) => (
						<option key={value} value={value}>
							{name}
						</option>
					))}
				</select>
			)}
		</Field>
	);
}
