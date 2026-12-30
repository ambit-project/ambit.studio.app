import { useForm } from "@tanstack/react-form";
import { useRef } from "react";
import type { AccountRole } from "#/api/generated/gateway/models";
import { placeErrors } from "#/api/placeErrors";
import { TextField } from "#/components/fields/TextField";
import { DialogBody, DialogButtons } from "#/components/forms/FormDialog";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { ROLE_CODES, ROLES } from "#/features/accounts/roles";

const FIELDS = ["login", "name", "roles"] as const;

export type AccountValues = { login: string; name: string; roles: AccountRole[] };

type Props = {
	values: AccountValues;
	submit: string;
	error: unknown;
	/** Rejects when the API refuses. */
	onSave: (values: AccountValues) => Promise<unknown>;
};

/** The database checks the values, so its rules are not repeated here. */
export function AccountForm({ values, submit, error, onSave }: Props) {
	const element = useRef<HTMLFormElement>(null);
	const refused = placeErrors(error, FIELDS);
	const form = useForm({
		defaultValues: values,
		onSubmit: async ({ value }) => {
			try {
				await onSave(value);
			} catch (error) {
				const { first } = placeErrors(error, FIELDS);
				element.current?.querySelector<HTMLInputElement>(`[name="${first}"]`)?.focus();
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
				{refused.rest != null && <ErrorAlert error={refused.rest} />}
				<form.Field name="name">
					{(field) => (
						<TextField
							label="Name"
							name={field.name}
							autoComplete="off"
							value={field.state.value}
							onChange={(event) => field.handleChange(event.target.value)}
							error={refused.texts.name}
						/>
					)}
				</form.Field>
				<form.Field name="login">
					{(field) => (
						<TextField
							label="Login"
							name={field.name}
							autoComplete="off"
							autoCapitalize="none"
							spellCheck={false}
							value={field.state.value}
							onChange={(event) => field.handleChange(event.target.value)}
							error={refused.texts.login}
						/>
					)}
				</form.Field>
				<form.Field name="roles">
					{(field) => (
						<fieldset
							className="grid gap-2"
							aria-describedby={refused.texts.roles ? "roles-error" : undefined}
						>
							<legend className="mb-2 font-medium">Roles</legend>
							{ROLE_CODES.map((role) => (
								<label key={role} className="flex items-start gap-2.5">
									<input
										type="checkbox"
										name="roles"
										className="mt-0.75 size-4 accent-primary"
										checked={field.state.value.includes(role)}
										onChange={(event) =>
											field.handleChange(
												event.target.checked
													? [...field.state.value, role]
													: field.state.value.filter((other) => other !== role),
											)
										}
									/>
									<span>
										<span className="font-semibold">{ROLES[role].name}</span>
										<span className="block text-muted-foreground">{ROLES[role].about}</span>
									</span>
								</label>
							))}
							{refused.texts.roles && (
								<p id="roles-error" className="font-medium text-destructive">
									{refused.texts.roles}
								</p>
							)}
						</fieldset>
					)}
				</form.Field>
			</DialogBody>
			<form.Subscribe selector={(state) => state.isSubmitting}>
				{(saving) => <DialogButtons saving={saving} submit={submit} />}
			</form.Subscribe>
		</form>
	);
}
