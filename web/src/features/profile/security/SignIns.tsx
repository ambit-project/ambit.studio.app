import type { SignInResponse } from "#/api/generated/gateway/models";
import { dayAndTime } from "#/components/data/dates";
import { StatusMark } from "#/components/data/StatusMark";
import { Section } from "#/components/layout/Section";
import { Origin } from "#/features/profile/security/Origin";

/** Also the failed ones, so a person notices when somebody guesses their password. */
export function SignIns({ signIns }: { signIns: SignInResponse[] }) {
	return (
		<Section title="Last sign-ins">
			{signIns.length === 0 ? (
				<p className="text-muted-foreground">None in the last 30 days.</p>
			) : (
				<ul aria-label="Last sign-ins" className="-my-2 divide-y">
					{signIns.map(({ id, succeeded, attemptedAt, ...origin }) => (
						<li
							key={id}
							className="grid gap-x-4 gap-y-0.5 py-2 sm:grid-cols-[9.5rem_9rem_1fr] sm:items-baseline"
						>
							<time dateTime={attemptedAt} className="font-mono text-xs">
								{dayAndTime(attemptedAt)}
							</time>
							<StatusMark tone={succeeded ? "success" : "danger"}>
								{succeeded ? "Signed in" : "Wrong password"}
							</StatusMark>
							<Origin {...origin} />
						</li>
					))}
				</ul>
			)}
		</Section>
	);
}
