import { Link } from "@tanstack/react-router";
import type { MarketingRequestsRow } from "#/api/generated/marketing/models";
import { None } from "#/components/data/None";
import { DataTable } from "#/components/lists/DataTable";
import { DueDay } from "#/features/marketing/DueDay";
import { RequestMark } from "#/features/marketing/RequestMark";
import { type RequestFilters, sortChange, sortedBy } from "#/features/marketing/requestFilters";
import { channelName, kindName, statusOf } from "#/features/marketing/requests";

type Props = { requests: MarketingRequestsRow[] };

type TableProps = Props & { filters: RequestFilters; onSort: (change: RequestFilters) => void };

/** Columns that are only on a wide screen. */
const WIDE = "max-xl:hidden";

export function RequestTable({ requests, filters, onSort }: TableProps) {
	const sort = (column: Parameters<typeof sortedBy>[1]) => ({
		sorted: sortedBy(filters, column),
		onSort: () => onSort(sortChange(filters, column)),
	});
	return (
		<DataTable
			label="Requests"
			rows={requests}
			nameOf={({ title }) => title}
			addressOf={({ id }) => `/marketing/${id}`}
			columns={[
				{
					name: "Title",
					sort: sort("title"),
					cellClass: "wrap-anywhere",
					cell: (request) => <RequestLink request={request} />,
					text: ({ title }) => title,
				},
				{
					name: "Kind",
					cellClass: "whitespace-nowrap",
					cell: ({ kind }) => kindName(kind),
					text: ({ kind }) => kindName(kind),
				},
				{
					name: "Channel",
					className: WIDE,
					cellClass: "whitespace-nowrap",
					cell: ({ channel }) => (channel ? channelName(channel) : <None />),
					text: ({ channel }) => channel && channelName(channel),
				},
				{
					name: "Status",
					cell: ({ status }) => <RequestMark status={status} />,
					text: ({ status }) => statusOf(status).name,
				},
				{
					name: "Due",
					sort: sort("dueOn"),
					cellClass: "whitespace-nowrap",
					cell: (request) => <DueDay request={request} />,
					text: ({ dueOn }) => dueOn,
				},
				{
					name: "Ordered by",
					className: WIDE,
					sort: sort("orderedByName"),
					cell: ({ orderedByName }) => orderedByName,
					text: ({ orderedByName }) => orderedByName,
				},
				{
					name: "Assigned to",
					sort: sort("assigneeName"),
					cell: ({ assigneeName }) => assigneeName ?? <None />,
					text: ({ assigneeName }) => assigneeName,
				},
			]}
		/>
	);
}

export function RequestCards({ requests }: Props) {
	return (
		<ul aria-label="Requests" className="md:hidden">
			{requests.map((request) => (
				<li key={request.id} className="grid gap-1 border-b py-2.5 last:border-b-0">
					<RequestLink request={request} />
					<span>
						{kindName(request.kind)}
						{request.channel && `, ${channelName(request.channel)}`}
					</span>
					<span className="flex flex-wrap items-center justify-between gap-x-3 gap-y-1">
						<RequestMark status={request.status} />
						<span>
							<span className="text-muted-foreground">Due </span>
							<DueDay request={request} />
						</span>
					</span>
					<span className="wrap-anywhere text-muted-foreground">
						{request.orderedByName}
						{request.assigneeName && `, assigned to ${request.assigneeName}`}
					</span>
				</li>
			))}
		</ul>
	);
}

function RequestLink({ request: { id, title } }: { request: MarketingRequestsRow }) {
	return (
		<Link
			to="/marketing/$requestId"
			params={{ requestId: id }}
			className="font-medium text-foreground underline-offset-4 hover:underline max-md:py-1.5"
		>
			{title}
		</Link>
	);
}
