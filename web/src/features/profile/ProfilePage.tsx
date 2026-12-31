import { useQuery } from "@tanstack/react-query";
import { Trash2 } from "lucide-react";
import type { ReactNode } from "react";
import type { ProfileResponse } from "#/api/generated/gateway/models";
import { DataState } from "#/components/data/DataState";
import { day } from "#/components/data/dates";
import { StatusMark } from "#/components/data/StatusMark";
import { Page } from "#/components/layout/Page";
import { Section } from "#/components/layout/Section";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Avatar, pictureOf } from "#/components/people/Avatar";
import { Button } from "#/components/ui/button";
import { useMe } from "#/features/auth/authQueries";
import { PERMISSIONS, type Permission } from "#/features/auth/permissions";
import { roleNames } from "#/features/auth/roles";
import { AvatarDialog } from "#/features/profile/AvatarDialog";
import { profileQuery, useRemoveAvatar } from "#/features/profile/profileQueries";
import { AgentKeys } from "#/features/profile/security/AgentKeys";
import { Sessions } from "#/features/profile/security/Sessions";
import { SignIns } from "#/features/profile/security/SignIns";

/** The own profile, or of anybody for whoever manages accounts. */
export function ProfilePage({ id }: { id: string }) {
	const own = useMe().id === id;
	const profile = useQuery(profileQuery(id));
	const person = profile.data;
	return (
		<Page
			title={person?.name ?? "Profile"}
			before={
				person && <Avatar name={person.name} size="large" picture={pictureOf(person.avatar)} />
			}
			beside={person && !person.isActive && <StatusMark tone="neutral">Blocked</StatusMark>}
			actions={person && <Actions person={person} own={own} />}
			card
		>
			<DataState query={profile}>
				{(data) => (
					<>
						<About person={data} />
						<Sessions person={data} own={own} />
						<AgentKeys person={data} own={own} />
						<SignIns signIns={data.signIns} />
					</>
				)}
			</DataState>
		</Page>
	);
}

function Actions({ person, own }: { person: ProfileResponse; own: boolean }) {
	const remove = useRemoveAvatar(person.id);
	return (
		<div className="flex flex-wrap items-center gap-2">
			{remove.error && <ErrorAlert error={remove.error} />}
			{person.avatar && (
				<Button
					variant="outline"
					disabled={remove.isPending}
					focusableWhenDisabled
					onClick={() => remove.mutate()}
				>
					<Trash2 aria-hidden />
					Remove picture
				</Button>
			)}
			{own && <AvatarDialog person={person} />}
		</div>
	);
}

function About({ person }: { person: ProfileResponse }) {
	return (
		<Section title="About">
			<dl className="grid gap-x-4 gap-y-2.5 sm:grid-cols-[9rem_1fr]">
				<Row name="Login">{person.login}</Row>
				<Row name="Roles">{roleNames(person.roles)}</Row>
				<Row name="May">
					<ul className="grid gap-1">
						{person.permissions.map((code) => (
							<li key={code}>
								{PERMISSIONS[code as Permission]?.name ?? code}{" "}
								<code className="font-mono text-xs text-muted-foreground">{code}</code>
							</li>
						))}
					</ul>
				</Row>
				<Row name="Account since">{day(person.createdAt)}</Row>
			</dl>
		</Section>
	);
}

function Row({ name, children }: { name: string; children: ReactNode }) {
	return (
		<div className="contents">
			<dt className="text-muted-foreground">{name}</dt>
			<dd className="min-w-0 wrap-anywhere max-sm:mb-1.5">{children}</dd>
		</div>
	);
}
