import { useQuery } from "@tanstack/react-query";
import { Link, type LinkProps } from "@tanstack/react-router";
import { cn } from "cn";
import { DataState } from "#/components/data/DataState";
import { useCan, useMe } from "#/features/auth/authQueries";
import { dashboardQuery } from "#/features/home/homeQueries";

/** How much waits. Each number leads to where it can be dealt with. */
export function Numbers() {
	const numbers = useQuery(dashboardQuery);
	const { id } = useMe();
	const seesAll = useCan("leads.all");
	// Only a manager can choose a person in the calendar.
	const search = seesAll ? { person: id } : {};
	return (
		<DataState query={numbers}>
			{(row) => (
				<ul aria-label="What waits" className="grid grid-cols-2 gap-3 lg:grid-cols-4">
					<Tile
						name="Overdue tasks"
						value={row?.overdueCount}
						warns
						to="/calendar"
						search={search}
					/>
					<Tile name="Later today" value={row?.todayCount} to="/calendar" search={search} />
					<Tile name="Open leads" value={row?.openLeadsCount} to="/leads" />
					<Tile
						name="Without a next step"
						value={row?.leadsWithoutNextStepCount}
						warns
						to="/leads"
						search={{ view: "list", sort: "nextStepAt", desc: true }}
					/>
				</ul>
			)}
		</DataState>
	);
}

type TileProps = Pick<LinkProps, "to" | "search"> & {
	name: string;
	value: number | null | undefined;
	/** Anything above zero should not be there. */
	warns?: boolean;
};

function Tile({ name, value, warns, ...link }: TileProps) {
	const count = value ?? 0;
	return (
		<li>
			<Link
				{...link}
				className="grid h-full content-between gap-0.5 rounded-lg border bg-card px-4 py-3 hover:border-line hover:bg-accent"
			>
				<span className="text-muted-foreground">{name}</span>
				<span
					className={cn("text-2xl font-bold tabular-nums", warns && count > 0 && "text-warning")}
				>
					{count}
				</span>
			</Link>
		</li>
	);
}
