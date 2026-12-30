import { useForm } from "@tanstack/react-form";
import { useNavigate } from "@tanstack/react-router";
import { useRef } from "react";
import { z } from "zod";
import { placeErrors } from "#/api/placeErrors";
import { TextField } from "#/components/fields/TextField";
import { SubmitButton } from "#/components/forms/SubmitButton";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { SuccessAlert } from "#/components/messages/SuccessAlert";
import { Button } from "#/components/ui/button";
import { AuthLayout } from "#/features/auth/AuthLayout";
import { useChangePassword, useMe, useSignOut } from "#/features/auth/authQueries";

const FIELDS = [
	{ name: "currentPassword", label: "Current password", autoComplete: "current-password" },
	{ name: "newPassword", label: "New password", autoComplete: "new-password" },
	{ name: "repeatedPassword", label: "Repeat new password", autoComplete: "new-password" },
] as const;

const password = z.string().min(1, "Fill this in.");

/** Only the API knows which passwords are good enough. */
const passwords = z
	.object({ currentPassword: password, newPassword: password, repeatedPassword: password })
	.refine((value) => value.repeatedPassword === value.newPassword, {
		path: ["repeatedPassword"],
		message: "This is not the same as the new password.",
	});

export function ChangePasswordPage({ returnTo }: { returnTo: string }) {
	const me = useMe();
	const navigate = useNavigate();
	const change = useChangePassword();
	const signOut = useSignOut();
	const element = useRef<HTMLFormElement>(null);
	const refused = placeErrors(change.error, ["currentPassword", "newPassword"]);

	const focus = (name: string | undefined) =>
		element.current?.querySelector<HTMLInputElement>(`[name="${name}"]`)?.focus();

	const form = useForm({
		defaultValues: { currentPassword: "", newPassword: "", repeatedPassword: "" },
		validators: { onSubmit: passwords },
		onSubmitInvalid: ({ formApi }) =>
			focus(FIELDS.find(({ name }) => !formApi.getFieldMeta(name)?.isValid)?.name),
		onSubmit: async ({ value: { currentPassword, newPassword }, formApi }) => {
			try {
				await change.mutateAsync({ currentPassword, newPassword });
			} catch (error) {
				focus(placeErrors(error, ["currentPassword", "newPassword"]).first);
				return;
			}
			formApi.reset();
			if (me.mustChangePassword) {
				await navigate({ href: returnTo, replace: true });
			}
		},
	});

	return (
		<AuthLayout>
			<h1>{me.mustChangePassword ? "Choose your own password" : "Change password"}</h1>
			{me.mustChangePassword && <p>The one you have is temporary. Change it to continue.</p>}
			{change.isSuccess && !me.mustChangePassword && (
				<SuccessAlert>Your password has been changed. Your other sessions have ended.</SuccessAlert>
			)}
			{refused.rest != null && <ErrorAlert error={refused.rest} />}
			{signOut.error && <ErrorAlert error={signOut.error} />}
			<form
				ref={element}
				noValidate
				className="grid gap-4"
				onSubmit={(event) => {
					event.preventDefault();
					form.handleSubmit();
				}}
			>
				{/* Tells a password manager whose password this is. */}
				<input type="text" autoComplete="username" value={me.login} readOnly hidden />
				{FIELDS.map(({ name, label, autoComplete }) => (
					<form.Field key={name} name={name}>
						{(field) => (
							<TextField
								label={label}
								type="password"
								className="h-10"
								name={name}
								autoComplete={autoComplete}
								hint={name === "newPassword" ? "At least 12 characters." : undefined}
								value={field.state.value}
								onChange={(event) => field.handleChange(event.target.value)}
								error={
									field.state.meta.errors[0]?.message ??
									(name === "repeatedPassword" ? undefined : refused.texts[name])
								}
							/>
						)}
					</form.Field>
				))}
				<form.Subscribe selector={(state) => state.isSubmitting}>
					{(saving) => (
						<SubmitButton size="lg" saving={saving}>
							Change password
						</SubmitButton>
					)}
				</form.Subscribe>
			</form>
			{me.mustChangePassword ? (
				<Button
					variant="link"
					className="justify-self-start px-0"
					disabled={signOut.isPending}
					onClick={() => signOut.mutate()}
				>
					Sign out
				</Button>
			) : (
				<Button
					variant="link"
					className="justify-self-start px-0"
					onClick={() => navigate({ href: returnTo })}
				>
					Back
				</Button>
			)}
		</AuthLayout>
	);
}
