import { cn } from "cn";
import { ArrowDown, ArrowUp } from "lucide-react";
import { ACTION_KINDS, type ActionKind, ALL_KINDS, kindFor } from "#/components/data/actionKinds";
import { Avatar } from "#/components/people/Avatar";
import type { PersonWork } from "#/features/actions/report/reportQueries";

type Chosen = { person?: string; kind?: ActionKind };

type Props = {
	people: PersonWork[];
	isFinished: boolean;
	/** Whose actions of which kind are on the list below. */
	chosen: Chosen;
	onChoose: (chosen: Chosen) => void;
};

/** One person under another. All bars begin in one place and have one scale, so they can be compared. */
export function WorkRows({ people, isFinished, chosen, onChoose }: Props) {
	const highest = Math.max(1, ...people.map(({ totalCount }) => totalCount));
	return (
		<ul aria-label="Work by person">
			{people.map((person) => {
				const { userId, userName, totalCount, companiesCount } = person;
				return (
					<li
						key={userId}
						className="grid grid-cols-[minmax(0,1fr)_auto] items-center gap-x-6 gap-y-2.5 border-b px-4 py-4 last:border-b-0 lg:grid-cols-[12rem_minmax(0,1fr)_8.5rem_5.5rem]"
					>
						<h2 className="flex min-w-0 items-center gap-3 text-base">
							<Avatar name={userName} />
							<span className="wrap-anywhere">{userName}</span>
						</h2>
						<div className="grid min-w-0 gap-1.5 max-lg:order-1 max-lg:col-span-2">
							<Bar person={person} highest={highest} />
							<div className="-ml-2 flex flex-wrap gap-x-1.5">
								{ALL_KINDS.map((kind) => {
									const { icon: Icon, fill } = ACTION_KINDS[kind];
									const count = countOf(person, kind);
									const pressed = chosen.person === userId && chosen.kind === kind;
									return (
										<button
											key={kind}
											type="button"
											aria-pressed={pressed}
											aria-label={`${count} ${kindFor(kind, count)} of ${userName}`}
											onClick={() => onChoose(pressed ? {} : { person: userId, kind })}
											className={cn(
												"inline-flex h-8 items-center gap-1.5 rounded-md px-2 whitespace-nowrap max-md:h-10",
												pressed ? "bg-selected" : "hover:bg-accent",
												count === 0 && !pressed && "text-muted-foreground",
											)}
										>
											<span className={cn("size-2.5 rounded-xs", fill)} aria-hidden />
											<Icon className="size-4" aria-hidden />
											<strong>{count}</strong> {kindFor(kind, count)}
										</button>
									);
								})}
							</div>
						</div>
						<div className="flex items-baseline gap-x-2.5 lg:grid lg:gap-1">
							<strong className="text-3xl leading-none">{totalCount}</strong>
							<Change person={person} isFinished={isFinished} />
						</div>
						<p className="text-muted-foreground max-lg:order-1 max-lg:col-span-2">
							<strong className="text-foreground lg:block lg:text-xl">{companiesCount}</strong>{" "}
							{companiesCount === 1 ? "company" : "companies"}
						</p>
					</li>
				);
			})}
		</ul>
	);
}

/** The numbers are under it, so it is only for the eyes. */
function Bar({ person, highest }: { person: PersonWork; highest: number }) {
	return (
		<div
			aria-hidden
			className="flex h-3.5 gap-0.5"
			style={{ width: `${(person.totalCount / highest) * 100}%` }}
		>
			{ALL_KINDS.filter((kind) => countOf(person, kind) > 0).map((kind) => (
				<span
					key={kind}
					className={cn("min-w-0.75 last:rounded-r", ACTION_KINDS[kind].fill)}
					style={{ flex: countOf(person, kind) }}
				/>
			))}
		</div>
	);
}

/** The sign, the arrow and the colour say the same. A period that still lasts has no colour, because it will grow. */
function Change({ person: { totalCount, previousCount }, isFinished }: ChangeProps) {
	const change = totalCount - previousCount;
	const Icon = change > 0 ? ArrowUp : ArrowDown;
	return (
		<p className="flex items-center gap-1 whitespace-nowrap">
			<span
				className={cn(
					"inline-flex items-center gap-0.5 font-medium",
					isFinished && change > 0 && "text-success-strong",
					isFinished && change < 0 && "text-destructive",
				)}
			>
				{change !== 0 && <Icon className="size-3.5" aria-hidden />}
				{change > 0 ? `+${change}` : change}
			</span>
			<span className="text-muted-foreground">from {previousCount}</span>
		</p>
	);
}

type ChangeProps = { person: PersonWork; isFinished: boolean };

const countOf = ({ callsCount, emailsCount, meetingsCount }: PersonWork, kind: ActionKind) =>
	({ call: callsCount, email: emailsCount, meeting: meetingsCount })[kind];
