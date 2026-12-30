import { useForm } from "@tanstack/react-form";
import { type ComponentProps, type ReactNode, useRef, useState } from "react";
import { placeErrors } from "#/api/placeErrors";
import { type Option, SelectField } from "#/components/fields/SelectField";
import { TextField } from "#/components/fields/TextField";
import { DialogBody, DialogButtons } from "#/components/forms/FormDialog";
import { ErrorAlert } from "#/components/messages/ErrorAlert";

export type FormField<Name extends string> = Pick<ComponentProps<"input">, "type" | "inputMode"> & {
	/** As in the API, so a refusal finds its field. */
	name: Name;
	label: string;
	/** Something to choose from, instead of a text. */
	options?: Option[];
	/** The name of the choice that means nothing. */
	none?: string;
	/** Something else than a text or a choice. */
	render?: (control: FieldControl, otherValue: (name: Name) => string) => ReactNode;
	/** What the database could not understand at all, so it is not sent. */
	check?: (value: string) => string | undefined;
	/** A field that only sometimes has a meaning. What was typed in it is kept, so the caller leaves it out of the request. */
	when?: (values: Record<Name, string>) => boolean;
};

export type FieldControl = {
	name: string;
	label: string;
	value: string;
	error: string | undefined;
	onChange: (value: string) => void;
};

type Props<Name extends string> = {
	fields: FormField<Name>[];
	values: Record<Name, string>;
	submit: string;
	error: unknown;
	/** Something more important than the error, in its place. */
	notice?: ReactNode;
	/** What follows from the values, below the fields. */
	below?: (values: Record<Name, string>) => ReactNode;
	/** Rejects when the API refuses. */
	onSave: (values: Record<Name, string>) => Promise<unknown>;
};

/** A form of texts and choices in a window. The database checks the values, so its rules are not repeated here. */
export function DialogForm<Name extends string>({
	fields,
	values,
	submit,
	error,
	notice,
	below,
	onSave,
}: Props<Name>) {
	const element = useRef<HTMLFormElement>(null);
	const names = fields.map(({ name }) => name);
	const refused = placeErrors(error, names);
	// Nobody is told about a mistake before the end of typing.
	const [sent, setSent] = useState(false);
	const focus = (name: string | undefined) =>
		element.current?.querySelector<HTMLElement>(`[name="${name}"]`)?.focus();
	const form = useForm({
		defaultValues: values as Record<string, string>,
		onSubmit: async ({ value }) => {
			const wrong = fields.find(
				({ name, check, when }) =>
					when?.(value as Record<Name, string>) !== false && check?.(value[name] ?? ""),
			);
			setSent(true);
			if (wrong) {
				return focus(wrong.name);
			}
			try {
				await onSave(value as Record<Name, string>);
			} catch (error) {
				focus(placeErrors(error, names).first);
			}
		},
	});
	return (
		<form
			ref={element}
			noValidate
			className="flex min-h-0 flex-col"
			onSubmit={(event) => {
				event.preventDefault();
				form.handleSubmit();
			}}
		>
			<DialogBody>
				{notice ?? (refused.rest != null && <ErrorAlert error={refused.rest} />)}
				{fields.map(({ name, label, type, inputMode, options, none, render, check, when }) => (
					<form.Subscribe
						key={name}
						selector={({ values }) => when?.(values as Record<Name, string>) !== false}
					>
						{(shown) =>
							shown && (
								<form.Field name={name as string}>
									{(field) => {
										const control = {
											name,
											label,
											value: field.state.value,
											error: (sent && check?.(field.state.value)) || refused.texts[name],
											onChange: ({ target }: { target: { value: string } }) =>
												field.handleChange(target.value),
										};
										if (render) {
											return render(
												{ ...control, onChange: (value) => field.handleChange(value) },
												(other) => form.getFieldValue(other) ?? "",
											);
										}
										return options ? (
											<SelectField {...control} options={options} none={none} />
										) : (
											<TextField
												{...control}
												type={type}
												inputMode={inputMode}
												autoComplete="off"
											/>
										);
									}}
								</form.Field>
							)
						}
					</form.Subscribe>
				))}
				{below && (
					<form.Subscribe selector={({ values }) => values}>
						{(values) => below(values as Record<Name, string>)}
					</form.Subscribe>
				)}
			</DialogBody>
			<form.Subscribe selector={(state) => state.isSubmitting}>
				{(saving) => <DialogButtons saving={saving} submit={submit} />}
			</form.Subscribe>
		</form>
	);
}
