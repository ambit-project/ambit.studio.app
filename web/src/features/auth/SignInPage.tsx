import { useForm } from "@tanstack/react-form";
import { Link, useNavigate } from "@tanstack/react-router";
import { Info } from "lucide-react";
import { useRef } from "react";
import { TextField } from "#/components/fields/TextField";
import { SubmitButton } from "#/components/forms/SubmitButton";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Alert, AlertTitle } from "#/components/ui/alert";
import { AuthLayout } from "#/features/auth/AuthLayout";
import { useSignIn } from "#/features/auth/authQueries";
import { DEMO } from "#/features/auth/demo";

type Props = { returnTo: string; expired: boolean };

const required = ({ value }: { value: string }) => (value.trim() ? undefined : "Fill this in.");

export function SignInPage({ returnTo, expired }: Props) {
	const navigate = useNavigate();
	const signIn = useSignIn();
	const password = useRef<HTMLInputElement>(null);
	const form = useForm({
		defaultValues: DEMO,
		onSubmit: async ({ value, formApi }) => {
			try {
				await signIn.mutateAsync(value);
			} catch {
				formApi.setFieldValue("password", "");
				password.current?.focus();
				return;
			}
			await navigate({ href: returnTo, replace: true });
		},
	});

	return (
		<AuthLayout>
			<h1>Sign in</h1>
			{signIn.error ? (
				<ErrorAlert error={signIn.error} />
			) : (
				expired && (
					<Alert role="status" className="bg-accent px-4 py-3">
						<Info aria-hidden />
						<AlertTitle>Your session has ended. Sign in to continue.</AlertTitle>
					</Alert>
				)
			)}
			<form
				noValidate
				className="grid gap-4"
				onSubmit={(event) => {
					event.preventDefault();
					form.handleSubmit();
				}}
			>
				<form.Field name="login" validators={{ onSubmit: required }}>
					{(field) => (
						<TextField
							label="Login"
							className="h-10"
							name={field.name}
							autoComplete="username"
							autoCapitalize="none"
							spellCheck={false}
							autoFocus
							value={field.state.value}
							onChange={(event) => field.handleChange(event.target.value)}
							error={field.state.meta.errors[0]}
						/>
					)}
				</form.Field>
				<form.Field name="password" validators={{ onSubmit: required }}>
					{(field) => (
						<TextField
							ref={password}
							label="Password"
							type="password"
							className="h-10"
							name={field.name}
							autoComplete="current-password"
							value={field.state.value}
							onChange={(event) => field.handleChange(event.target.value)}
							error={field.state.meta.errors[0]}
						/>
					)}
				</form.Field>
				<form.Subscribe selector={(state) => state.isSubmitting}>
					{(saving) => (
						<SubmitButton size="lg" saving={saving}>
							Sign in
						</SubmitButton>
					)}
				</form.Subscribe>
			</form>
			<p className="text-muted-foreground">
				Forgot your password? Ask an administrator for a temporary one.
			</p>
			{DEMO.password && (
				<Link
					to="/quicklogin"
					className="justify-self-start font-medium text-foreground underline-offset-4 hover:underline"
				>
					Choose a sample person instead
				</Link>
			)}
		</AuthLayout>
	);
}
