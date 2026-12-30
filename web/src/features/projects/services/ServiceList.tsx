import type { ReactNode } from "react";
import type { DeliveryProjectServicesRow } from "#/api/generated/delivery/models";
import { None } from "#/components/data/None";
import { StatusMark } from "#/components/data/StatusMark";
import { Table } from "#/components/data/Table";
import { DueDay } from "#/features/projects/DueDay";
import { KINDS, priceOf, SERVICE_STATUSES } from "#/features/projects/services/services";

type Props = {
	services: DeliveryProjectServicesRow[];
	/** Nothing for somebody who may only look. */
	actions: ((service: DeliveryProjectServicesRow) => ReactNode) | undefined;
};

export function ServiceTable({ services, actions }: Props) {
	return (
		<Table
			label="Services"
			head={[
				"Service",
				"Kind",
				{ name: "Net price", className: "text-right" },
				"Paid until",
				"Status",
				...(actions ? [{ name: "Actions", className: "w-20" }] : []),
			]}
		>
			{services.map((service) => (
				<tr key={service.id}>
					<td className="wrap-anywhere">
						<ServiceName service={service} />
					</td>
					<td className="whitespace-nowrap">{KINDS[service.kind] ?? service.kind}</td>
					<td className="text-right font-mono text-xs whitespace-nowrap">{priceOf(service)}</td>
					<td className="whitespace-nowrap">{paidUntil(service) ?? <None />}</td>
					<td>
						<ServiceMark status={service.status} />
					</td>
					{actions && <td>{actions(service)}</td>}
				</tr>
			))}
		</Table>
	);
}

export function ServiceCards({ services, actions }: Props) {
	return (
		<ul aria-label="Services" className="md:hidden">
			{services.map((service) => (
				<li key={service.id} className="flex items-start gap-2 border-b py-2.5 last:border-b-0">
					<div className="grid min-w-0 flex-1 justify-items-start gap-0.5">
						<ServiceName service={service} />
						<span className="text-muted-foreground">{KINDS[service.kind] ?? service.kind}</span>
						<span className="font-mono text-xs">{priceOf(service)}</span>
						{service.renewsOn && (
							<span className="flex flex-wrap gap-x-2">
								<span className="text-muted-foreground">Paid until</span>
								{paidUntil(service)}
							</span>
						)}
						<ServiceMark status={service.status} />
					</div>
					{actions?.(service)}
				</li>
			))}
		</ul>
	);
}

function ServiceName({ service: { name, domainName } }: { service: DeliveryProjectServicesRow }) {
	return (
		<span className="grid py-0.5">
			<span className="font-semibold">{name}</span>
			{domainName && domainName !== name && (
				<span className="font-mono text-xs text-muted-foreground">{domainName}</span>
			)}
		</span>
	);
}

/** Nobody waits for the renewal of a service that has ended. */
const paidUntil = ({ renewsOn, status }: DeliveryProjectServicesRow) =>
	renewsOn && status === "active" ? <DueDay day={renewsOn} late="overdue" /> : undefined;

function ServiceMark({ status }: { status: string }) {
	const { name, tone } = SERVICE_STATUSES[status as keyof typeof SERVICE_STATUSES];
	return <StatusMark tone={tone}>{name}</StatusMark>;
}
