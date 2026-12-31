import { dayAndTime } from "#/components/data/dates";
import { None } from "#/components/data/None";
import { StatusMark } from "#/components/data/StatusMark";
import { kindOfChange } from "#/components/history/changes";
import { DataTable } from "#/components/lists/DataTable";
import { Button } from "#/components/ui/button";
import { KINDS } from "#/features/audit/auditFilters";
import { type Change, fieldsOf, recordOf } from "#/features/audit/changes";
import type { Opened } from "#/features/audit/details/ChangeDialog";
import { tableOf } from "#/features/audit/tables";

type Props = {
	changes: Change[];
	people: ReadonlyMap<string, string> | undefined;
	onOpen: (opened: Opened) => void;
};

/** More of them are in the details. */
const FIELDS = 3;

export function ChangeTable({ changes, people, onOpen }: Props) {
	const whatOf = ({ change }: { change: Change }) =>
		`${tableOf(change.table).name}: ${recordOf(change, people)}`;
	return (
		<DataTable
			label="Changes"
			rows={changes.map((change) => ({ id: String(change.id), change }))}
			nameOf={whatOf}
			columns={[
				{
					name: "When",
					cellClass: "whitespace-nowrap font-mono text-xs",
					cell: ({ change }) => <Moment change={change} />,
					text: ({ change }) => change.changedAt,
				},
				{
					name: "Who",
					cell: ({ change }) => <Who change={change} />,
					text: ({ change }) => whoOf(change),
				},
				{
					name: "What",
					cellClass: "wrap-anywhere",
					cell: ({ change }) => <What change={change} people={people} />,
					text: whatOf,
				},
				{
					name: "Change",
					cell: ({ change }) => <KindMark change={change} />,
					text: ({ change }) => KINDS[kindOfChange(change)].name,
				},
				{
					name: "Fields",
					className: "max-lg:hidden",
					cell: ({ change }) => <Fields change={change} />,
					text: ({ change }) => fieldsOf(change).join(", "),
				},
				{
					name: "More",
					className: "w-px",
					cell: ({ change }) => <Details change={change} people={people} onOpen={onOpen} />,
					text: ({ change }) => change.rowId,
				},
			]}
		/>
	);
}

export function ChangeCards({ changes, people, onOpen }: Props) {
	return (
		<ul aria-label="Changes" className="md:hidden">
			{changes.map((change) => (
				<li key={change.id} className="grid gap-1 border-b py-2.5 last:border-b-0">
					<What change={change} people={people} />
					<span className="flex flex-wrap items-center gap-x-3 gap-y-1">
						<KindMark change={change} />
						<Fields change={change} />
					</span>
					<span className="flex items-center justify-between gap-x-3">
						<span className="text-muted-foreground">
							{whoOf(change) ?? "Unknown"},{" "}
							<span className="font-mono text-xs">
								<Moment change={change} />
							</span>
						</span>
						<Details change={change} people={people} onOpen={onOpen} />
					</span>
				</li>
			))}
		</ul>
	);
}

const whoOf = ({ actorName, source }: Change) =>
	actorName && source === "agent" ? `${actorName}, through an agent` : actorName;

const Who = ({ change }: { change: Change }) => whoOf(change) ?? <None />;

type OneProps = Pick<Props, "people"> & { change: Change };

function What({ change, people }: OneProps) {
	return (
		<span className="wrap-anywhere">
			<span className="text-muted-foreground">{tableOf(change.table).name}</span>{" "}
			<span className="font-medium">{recordOf(change, people)}</span>
		</span>
	);
}

const Moment = ({ change: { changedAt } }: { change: Change }) => (
	<time dateTime={changedAt}>{dayAndTime(changedAt)}</time>
);

export function KindMark({ change }: { change: Change }) {
	const { name, tone } = KINDS[kindOfChange(change)];
	return <StatusMark tone={tone}>{name}</StatusMark>;
}

function Fields({ change }: { change: Change }) {
	const fields = fieldsOf(change);
	const more = fields.length - FIELDS;
	return (
		<span className="text-muted-foreground">
			{fields.slice(0, FIELDS).join(", ")}
			{more > 0 && ` and ${more} more`}
		</span>
	);
}

function Details({ change, people, onOpen }: OneProps & Pick<Props, "onOpen">) {
	return (
		<Button
			variant="outline"
			size="sm"
			aria-haspopup="dialog"
			aria-label={`Details: ${tableOf(change.table).name} ${recordOf(change, people)}, ${dayAndTime(change.changedAt)}`}
			onClick={({ currentTarget }) => onOpen({ change, button: currentTarget })}
		>
			Details
		</Button>
	);
}
