import { Link } from "@tanstack/react-router";
import { KeyRound, LogOut } from "lucide-react";
import { useState } from "react";
import type { ProfileResponse, SessionResponse } from "#/api/generated/gateway/models";
import { dayAndTime } from "#/components/data/dates";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { Section } from "#/components/layout/Section";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Button, buttonVariants } from "#/components/ui/button";
import { useEndSessions } from "#/features/profile/profileQueries";
import { Origin } from "#/features/profile/security/Origin";

/** Where the person is signed in now, with a way to end it. */
export function Sessions({ person, own }: { person: ProfileResponse; own: boolean }) {
	const [asking, setAsking] = useState(false);
	const end = useEndSessions(person.id);
	const { sessions } = person;
	const others = sessions.filter((session) => !session.isCurrent);
	return (
		<Section
			title="Signed in now"
			action={
				own && (
					<Link
						to="/change-password"
						search={{ redirect: "/profile" }}
						className={buttonVariants({ variant: "outline", size: "sm" })}
					>
						<KeyRound aria-hidden />
						Change password
					</Link>
				)
			}
		>
			{end.error && <ErrorAlert error={end.error} />}
			{sessions.length === 0 ? (
				<p className="text-muted-foreground">Not signed in anywhere.</p>
			) : (
				<ul aria-label="Signed in now" className="-my-2 divide-y">
					{sessions.map((session) => (
						<SessionRow
							key={session.id}
							session={session}
							ending={end.isPending}
							onEnd={() => end.mutate(session.id)}
						/>
					))}
				</ul>
			)}
			{others.length > 1 && (
				<Button
					variant="outline"
					className="justify-self-start"
					disabled={end.isPending}
					focusableWhenDisabled
					onClick={() => setAsking(true)}
				>
					<LogOut aria-hidden />
					{own ? "Sign out everywhere else" : "Sign out everywhere"}
				</Button>
			)}
			<ConfirmDialog
				open={asking}
				title={own ? "Sign out everywhere else?" : `Sign ${person.name} out everywhere?`}
				keep="Keep signed in"
				confirm="Sign out"
				onKeep={() => setAsking(false)}
				onConfirm={() => {
					setAsking(false);
					end.mutate(undefined);
				}}
			>
				{own
					? "You stay signed in only in this browser. Text that is not saved elsewhere will be lost."
					: "Text that this person has not saved will be lost."}
			</ConfirmDialog>
		</Section>
	);
}

type RowProps = { session: SessionResponse; ending: boolean; onEnd: () => void };

function SessionRow({ session, ending, onEnd }: RowProps) {
	const { isCurrent, createdAt, lastUsedAt } = session;
	return (
		<li className="flex items-center justify-between gap-3 py-2">
			<div className="grid min-w-0 gap-0.5">
				<Origin {...session} />
				<span className="text-sm text-muted-foreground">
					Since <time dateTime={createdAt}>{dayAndTime(createdAt)}</time>, last used{" "}
					<time dateTime={lastUsedAt}>{dayAndTime(lastUsedAt)}</time>
				</span>
			</div>
			{isCurrent ? (
				<span className="shrink-0 font-medium text-success-strong">This browser</span>
			) : (
				<Button variant="outline" size="sm" disabled={ending} focusableWhenDisabled onClick={onEnd}>
					Sign out
				</Button>
			)}
		</li>
	);
}
