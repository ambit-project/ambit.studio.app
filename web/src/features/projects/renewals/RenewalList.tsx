import { Link } from "@tanstack/react-router";
import type { ReactNode } from "react";
import type { DeliveryRenewalsRow } from "#/api/generated/delivery/models";
import { Table } from "#/components/data/Table";
import { DueDay } from "#/features/projects/DueDay";
import { KINDS, priceOf } from "#/features/projects/services/services";

type Props = {
	renewals: DeliveryRenewalsRow[];
	/** Nothing for somebody who may only look. */
	button: ((service: DeliveryRenewalsRow) => ReactNode) | undefined;
};

/** Columns that are only on a very wide screen. */
const WIDE = "max-2xl:hidden";

export function RenewalTable({ renewals, button }: Props) {
	return (
		<Table
			label="Renewals"
			head={[
				"Paid until",
				"Service",
				{ name: "Kind", className: WIDE },
				"Client",
				"Project",
				{ name: "Net price", className: "text-right" },
				...(button ? [{ name: "Actions", className: "w-28" }] : []),
			]}
		>
			{renewals.map((service) => (
				<tr key={service.id}>
					<td className="whitespace-nowrap">
						<PaidUntil service={service} />
					</td>
					<td className="wrap-anywhere">
						<ServiceName service={service} />
					</td>
					<td className={`${WIDE} whitespace-nowrap`}>{KINDS[service.kind ?? ""]}</td>
					<td className="wrap-anywhere">{service.clientName}</td>
					<td className="wrap-anywhere">
						<ProjectLink service={service} />
					</td>
					<td className="text-right font-mono text-xs whitespace-nowrap">{priceOf(service)}</td>
					{button && <td>{button(service)}</td>}
				</tr>
			))}
		</Table>
	);
}

export function RenewalCards({ renewals, button }: Props) {
	return (
		<ul aria-label="Renewals" className="md:hidden">
			{renewals.map((service) => (
				<li key={service.id} className="flex items-start gap-2 border-b py-2.5 last:border-b-0">
					<div className="grid min-w-0 flex-1 justify-items-start gap-0.5">
						<ServiceName service={service} />
						<span className="wrap-anywhere">{service.clientName}</span>
						<ProjectLink service={service} />
						<PaidUntil service={service} />
						<span className="font-mono text-xs">{priceOf(service)}</span>
					</div>
					{button?.(service)}
				</li>
			))}
		</ul>
	);
}

export const PaidUntil = ({ service: { renewsOn } }: { service: DeliveryRenewalsRow }) =>
	renewsOn && <DueDay day={renewsOn} late="overdue" />;

export function ServiceName({ service: { name, domainName } }: { service: DeliveryRenewalsRow }) {
	return (
		<span className="font-medium wrap-anywhere">
			{name}
			{domainName && domainName !== name && (
				<span className="ml-2 font-mono text-xs font-normal text-muted-foreground">
					{domainName}
				</span>
			)}
		</span>
	);
}

function ProjectLink({
	service: { projectId, projectName, projectCode },
}: {
	service: DeliveryRenewalsRow;
}) {
	return (
		<Link
			to="/projects/$projectId"
			params={{ projectId: projectId ?? "" }}
			className="text-foreground underline-offset-4 hover:underline max-md:py-1.5"
		>
			{projectName} <span className="font-mono text-xs whitespace-nowrap">{projectCode}</span>
		</Link>
	);
}
