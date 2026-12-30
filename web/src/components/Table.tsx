import { cn } from "cn";
import type { ReactNode } from "react";

/** A dense table with a head in the colour of the theme. On a phone the screen shows cards instead. */
export function Table({
	label,
	head,
	children,
}: {
	label: string;
	/** A class name puts the header where its cells are, e.g. to the right. */
	head: (string | { name: string; className: string })[];
	children: ReactNode;
}) {
	return (
		<table
			aria-label={label}
			className="w-full max-md:hidden in-data-panel:-mx-4 in-data-panel:w-[calc(100%+2rem)] in-data-panel:[&_:is(td,th):first-child]:pl-4 in-data-panel:[&_:is(td,th):last-child]:pr-4 [&_td]:h-7.5 [&_td]:px-3 [&_td]:py-0.5 [&_tbody_tr]:border-b [&_tbody_tr:last-child]:border-b-0 [&_tbody_tr:hover]:bg-accent"
		>
			<thead>
				<tr>
					{head
						.map((column) =>
							typeof column === "string" ? { name: column, className: "" } : column,
						)
						.map(({ name, className }) => (
							<th
								key={name}
								scope="col"
								className={cn(
									"h-7.5 bg-table-head px-3 text-left font-semibold text-table-head-foreground",
									className,
								)}
							>
								{name}
							</th>
						))}
				</tr>
			</thead>
			<tbody>{children}</tbody>
		</table>
	);
}
