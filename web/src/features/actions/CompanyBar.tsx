import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { X } from "lucide-react";
import { useEffect, useRef } from "react";
import type { CrmCompaniesRow } from "#/api/generated/crm/models";
import { ACTION_KINDS, type ActionKind, ALL_KINDS } from "#/components/data/actionKinds";
import { emailLink, phoneLink } from "#/components/data/ContactLinks";
import { DataState } from "#/components/data/DataState";
import { dayAndTime } from "#/components/data/dates";
import { Panel } from "#/components/layout/Panel";
import { Button } from "#/components/ui/button";
import {
	companyQuery,
	firstContactsQuery,
	latestActionsQuery,
} from "#/features/actions/actionQueries";
import type { LogAbout } from "#/features/actions/LogActionWindow";

type Props = {
	companyId: string;
	/** Chosen just now and not in an address from yesterday, so the keyboard comes here. */
	focus: boolean;
	onLog: (kind: ActionKind, about: LogAbout) => void;
	onClose: () => void;
};

/** The company somebody works with: whom to call, what has been done lately, and one click to write down more. */
export function CompanyBar({ companyId, focus, onLog, onClose }: Props) {
	const company = useQuery(companyQuery(companyId));
	const buttons = useRef<HTMLDivElement>(null);
	const loaded = company.data !== undefined;
	useEffect(() => {
		if (focus && loaded) {
			buttons.current?.querySelector("button")?.focus();
		}
	}, [focus, loaded]);
	return (
		<Panel>
			<section
				aria-label={company.data?.name ?? "Chosen company"}
				className="flex items-start gap-2 p-1"
			>
				<div className="min-w-0 flex-1">
					<DataState query={company}>
						{(row) => (
							<div className="grid gap-x-6 gap-y-4 lg:grid-cols-2">
								<div className="grid content-start gap-3">
									<Contacts company={row} />
									<div ref={buttons} className="flex flex-wrap gap-2">
										{ALL_KINDS.map((kind) => {
											const { one, icon: Icon } = ACTION_KINDS[kind];
											return (
												<Button
													key={kind}
													className="max-md:h-10"
													onClick={() => onLog(kind, { companyId, companyName: row.name })}
												>
													<Icon aria-hidden />
													Log {one}
												</Button>
											);
										})}
									</div>
								</div>
								<LatestActions companyId={companyId} />
							</div>
						)}
					</DataState>
				</div>
				<Button
					variant="ghost"
					size="icon"
					className="max-md:size-10"
					aria-label="Show leads of all companies"
					title="Show leads of all companies"
					onClick={onClose}
				>
					<X aria-hidden />
				</Button>
			</section>
		</Panel>
	);
}

function Contacts({ company }: { company: CrmCompaniesRow }) {
	const contacts = useQuery(firstContactsQuery(company.id));
	const people = [
		{ id: company.id, name: null, position: null, phone: company.phone, email: company.email },
		...(contacts.data?.items ?? []),
	].filter(({ name, phone, email }) => name || phone || email);
	return (
		<div className="grid gap-1.5">
			<h2 className="text-lg">
				<Link
					to="/companies/$companyId"
					params={{ companyId: company.id }}
					className="wrap-anywhere text-primary underline-offset-4 hover:underline"
				>
					{company.name}
				</Link>
			</h2>
			<ul aria-label="Contacts" className="grid gap-1">
				{people.map(({ id, name, position, phone, email }) => (
					<li key={id} className="flex flex-wrap items-baseline gap-x-3">
						<span>
							{name ?? "Office"}
							{position && <span className="text-muted-foreground">, {position}</span>}
						</span>
						{phoneLink(phone)}
						{emailLink(email)}
					</li>
				))}
			</ul>
			{contacts.data?.hasMore && (
				<p className="text-muted-foreground">There are more contacts on the page of the company.</p>
			)}
		</div>
	);
}

function LatestActions({ companyId }: { companyId: string }) {
	const actions = useQuery(latestActionsQuery(companyId));
	return (
		<div className="grid content-start gap-1.5">
			<h3 className="text-sm">Latest actions</h3>
			<DataState
				query={actions}
				isEmpty={({ items }) => items.length === 0}
				empty={<p>Nothing has been logged yet.</p>}
			>
				{({ items }) => (
					<ul aria-label="Latest actions" className="grid">
						{items.map(({ id, kind, happenedAt, userName, comment, leadTitle }) => {
							const { name, icon: Icon } = ACTION_KINDS[kind as ActionKind];
							return (
								<li key={id} className="flex gap-2 border-b py-1.5 first:pt-0 last:border-b-0">
									<Icon className="mt-1 size-4 shrink-0 text-muted-foreground" aria-label={name} />
									<div className="flex min-w-0 flex-1 flex-wrap items-baseline gap-x-3">
										<span className="wrap-anywhere">{comment ?? leadTitle ?? name}</span>
										<span className="text-muted-foreground">{userName}</span>
										<time
											dateTime={happenedAt}
											className="font-mono text-xs whitespace-nowrap text-muted-foreground sm:ml-auto"
										>
											{dayAndTime(happenedAt)}
										</time>
									</div>
								</li>
							);
						})}
					</ul>
				)}
			</DataState>
		</div>
	);
}
