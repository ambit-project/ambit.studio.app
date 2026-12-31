import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { useEffect, useRef } from "react";
import { ACTION_KINDS, type ActionKind, ALL_KINDS } from "#/components/data/actionKinds";
import { emailLink, phoneLink } from "#/components/data/ContactLinks";
import { DataState } from "#/components/data/DataState";
import { Panel } from "#/components/layout/Panel";
import { Button } from "#/components/ui/button";
import { companyQuery } from "#/features/actions/actionQueries";
import type { LogAbout } from "#/features/actions/LogActionWindow";
import { useCan } from "#/features/auth/authQueries";

type Props = {
	companyId: string;
	/** Chosen just now and not in an address from yesterday, so the keyboard comes here. */
	focus: boolean;
	onLog: (kind: ActionKind, about: LogAbout) => void;
};

/** The company somebody works with, and one click to write down what was done. */
export function CompanyBar({ companyId, focus, onLog }: Props) {
	const company = useQuery(companyQuery(companyId));
	const canLog = useCan("leads.manage");
	const buttons = useRef<HTMLDivElement>(null);
	const loaded = company.data !== undefined;
	useEffect(() => {
		if (focus && loaded) {
			buttons.current?.querySelector("button")?.focus();
		}
	}, [focus, loaded]);
	return (
		<Panel>
			<section aria-label={company.data?.name ?? "Chosen company"}>
				<DataState query={company}>
					{({ name, phone, email }) => (
						<div className="grid gap-3">
							<div className="flex flex-wrap items-baseline gap-x-4 gap-y-1">
								<h2 className="text-lg">
									<Link
										to="/companies/$companyId"
										params={{ companyId }}
										className="wrap-anywhere text-foreground underline-offset-4 hover:underline"
									>
										{name}
									</Link>
								</h2>
								{phoneLink(phone)}
								{emailLink(email)}
							</div>
							{canLog && (
								<div ref={buttons} className="flex flex-wrap gap-2">
									{ALL_KINDS.map((kind) => {
										const { one, icon: Icon } = ACTION_KINDS[kind];
										return (
											<Button
												key={kind}
												className="max-md:h-10"
												onClick={() => onLog(kind, { companyId, companyName: name })}
											>
												<Icon aria-hidden />
												Log {one}
											</Button>
										);
									})}
								</div>
							)}
						</div>
					)}
				</DataState>
			</section>
		</Panel>
	);
}
