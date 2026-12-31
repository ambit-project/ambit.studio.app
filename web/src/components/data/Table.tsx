import { cn } from "cn";
import { ArrowDown, ArrowUp, ChevronsUpDown } from "lucide-react";
import type { ReactNode } from "react";

export type Sorted = "ascending" | "descending" | "none";

type Column = {
	name: string;
	/** Something else than the name in the header, e.g. a box that chooses all rows. */
	content?: ReactNode;
	/** Puts the header where its cells are, e.g. to the right. */
	className?: string;
	/** The column can sort the list. */
	sort?: { sorted: Sorted; onSort: () => void };
};

type Props = {
	label: string;
	head: (string | Column)[];
	/** A row with sums. */
	foot?: ReactNode;
	children: ReactNode;
};

/** A dense table with a quiet head. On a phone the screen shows cards instead, but paper is not a phone. */
export function Table({ label, head, foot, children }: Props) {
	return (
		<table
			aria-label={label}
			className="w-full max-md:not-print:hidden in-data-panel:-mx-4 in-data-panel:w-[calc(100%+2rem)] in-data-panel:[&_:is(td,th):first-child]:pl-4 in-data-panel:[&_:is(td,th):last-child]:pr-4 [&_td]:h-9 [&_td]:px-3 [&_td]:py-1 [&_tbody_tr]:border-b [&_tbody_tr:last-child]:border-b-0 [&_tbody_tr:hover]:bg-accent [&_tbody_tr[data-selected]]:bg-selected"
		>
			<thead>
				<tr>
					{head
						.map((column): Column => (typeof column === "string" ? { name: column } : column))
						.map(({ name, content, className, sort }) => (
							<th
								key={name}
								scope="col"
								aria-sort={sort?.sorted}
								className={cn(
									"h-8.5 border-b bg-muted/60 px-3 text-left text-xs font-medium text-muted-foreground",
									className,
								)}
							>
								{sort ? <SortButton name={name} {...sort} /> : (content ?? name)}
							</th>
						))}
				</tr>
			</thead>
			<tbody>{children}</tbody>
			{foot && <tfoot className="border-t font-medium">{foot}</tfoot>}
		</table>
	);
}

const ICONS = { ascending: ArrowUp, descending: ArrowDown, none: ChevronsUpDown };

function SortButton({ name, sorted, onSort }: { name: string } & NonNullable<Column["sort"]>) {
	const Icon = ICONS[sorted];
	return (
		<button
			type="button"
			onClick={onSort}
			className="-mx-1 inline-flex items-center gap-1 rounded-sm px-1 hover:text-foreground"
		>
			{name}
			<Icon
				className={cn("size-3", sorted === "none" ? "opacity-50" : "text-foreground")}
				aria-hidden
			/>
		</button>
	);
}
