import { Link, useNavigate } from "@tanstack/react-router";
import { ArrowRight, LoaderCircle } from "lucide-react";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { AuthLayout } from "#/features/auth/AuthLayout";
import { useSignIn } from "#/features/auth/authQueries";
import { DEMO, DEMO_PEOPLE } from "#/features/auth/demo";

/** Only for a demonstration. It signs in the usual way, with the password that all of them have. */
export function QuickLoginPage() {
	const navigate = useNavigate();
	const signIn = useSignIn();
	return (
		<AuthLayout>
			<h1>Choose who you are</h1>
			{signIn.error && (
				<ErrorAlert error={signIn.error}>
					<p>
						The sample people are added by <code className="font-mono">./start.sh --seed</code>.
					</p>
				</ErrorAlert>
			)}
			<ul className="grid gap-2">
				{DEMO_PEOPLE.map(({ login, name, role }) => {
					const isChosen = signIn.isPending && signIn.variables.login === login;
					const Icon = isChosen ? LoaderCircle : ArrowRight;
					return (
						<li key={login}>
							<button
								type="button"
								aria-disabled={signIn.isPending}
								onClick={async () => {
									if (!signIn.isPending) {
										await signIn.mutateAsync({ login, password: DEMO.password }).then(
											() => navigate({ to: "/" }),
											() => {},
										);
									}
								}}
								className="flex w-full items-center gap-3 rounded-lg border bg-card px-4 py-2.5 text-left hover:border-line hover:bg-accent"
							>
								<span className="min-w-0 flex-1">
									<span className="block font-semibold">{name}</span>
									<span className="block text-muted-foreground">{role}</span>
								</span>
								<Icon
									className={`size-4 text-muted-foreground ${isChosen ? "animate-spin" : ""}`}
									aria-hidden
								/>
							</button>
						</li>
					);
				})}
			</ul>
			<Link
				to="/sign-in"
				className="justify-self-start font-semibold text-primary underline-offset-4 hover:underline"
			>
				Sign in with a password
			</Link>
		</AuthLayout>
	);
}
