import { ContextMenu } from "@base-ui/react/context-menu";
import { Menu } from "@base-ui/react/menu";
import { useRouter } from "@tanstack/react-router";
import {
	Check,
	Copy,
	Download,
	ExternalLink,
	Link2,
	type LucideIcon,
	SlidersHorizontal,
	SquareArrowOutUpRight,
	SquareCheck,
	X,
} from "lucide-react";
import { type MouseEvent, type ReactNode, useState } from "react";
import { type Sorted, Table } from "#/components/data/Table";
import { downloadCsv } from "#/components/lists/csv";
import { usePersisted } from "#/components/storage/usePersisted";
import { Button } from "#/components/ui/button";
import { MENU, MENU_ITEM, MENU_LINE } from "#/components/ui/menu";

export type DataColumn<Row> = {
	name: string;
	/** Of the header and of the cells. */
	className?: string;
	/** Only of the cells. */
	cellClass?: string;
	sort?: { sorted: Sorted; onSort: () => void };
	cell: (row: Row) => ReactNode;
	/** The value in a file for a spreadsheet. */
	text: (row: Row) => string | number | null | undefined;
};

type Props<Row> = {
	label: string;
	/** The first one says what the row is, so it cannot be hidden. */
	columns: [DataColumn<Row>, ...DataColumn<Row>[]];
	rows: Row[];
	nameOf: (row: Row) => string;
	/** The page of the row, when it has one. */
	addressOf?: (row: Row) => string;
};

/** One page of a list on a wide screen: columns to choose, rows to select, and a menu under the right button. */
export function DataTable<Row extends { id: string }>({
	label,
	columns,
	rows,
	nameOf,
	addressOf,
}: Props<Row>) {
	const { hidden, toggle } = useHidden(label);
	const [chosen, setChosen] = useState<ReadonlySet<string>>(new Set());
	const [pointed, setPointed] = useState<Row>();
	const shown = columns.filter(({ name }, index) => index === 0 || !hidden.has(name));
	// Rows of another page are not here any more, so nothing is done with them.
	const selected = rows.filter(({ id }) => chosen.has(id));
	const choose = (id: string) => {
		const next = new Set(selected.map((row) => row.id));
		if (!next.delete(id)) {
			next.add(id);
		}
		setChosen(next);
	};

	const point = (event: MouseEvent<HTMLElement>) => {
		const id = (event.target as HTMLElement).closest<HTMLElement>("[data-row]")?.dataset.row;
		const row = rows.find((one) => one.id === id);
		if (row) {
			setPointed(row);
		} else {
			// The head has no menu of its own, so the one of the browser opens.
			event.stopPropagation();
		}
	};

	const some = selected.length > 0;
	const all = some && selected.length === rows.length;
	return (
		<>
			<div className="-mx-4 flex h-10 items-center gap-1 border-b pr-2 pl-4 text-xs text-muted-foreground max-md:hidden print:hidden">
				<p role="status" className="mr-auto">
					{some ? `${selected.length} of ${rows.length} selected` : rowsText(rows.length)}
				</p>
				{some && (
					<>
						<Small icon={Copy} onClick={() => copy(selected.map((row) => nameOf(row)).join("\n"))}>
							Copy names
						</Small>
						<Small
							icon={Download}
							onClick={() =>
								downloadCsv(label.toLowerCase(), [
									shown.map(({ name }) => name),
									...selected.map((row) => shown.map(({ text }) => String(text(row) ?? ""))),
								])
							}
						>
							Export CSV
						</Small>
						<Small icon={X} onClick={() => setChosen(new Set())}>
							Clear selection
						</Small>
					</>
				)}
				<ColumnsMenu
					names={columns.slice(1).map(({ name }) => name)}
					hidden={hidden}
					onToggle={toggle}
				/>
			</div>
			<ContextMenu.Root>
				<ContextMenu.Trigger onContextMenuCapture={point} className="select-text">
					<Table
						label={label}
						head={[
							{
								name: "Selection",
								className: "w-px pr-0",
								content: (
									<Box
										label="Select all on this page"
										checked={all}
										partly={some && !all}
										onChange={() => setChosen(new Set(all ? [] : rows.map(({ id }) => id)))}
									/>
								),
							},
							...shown.map(({ name, className, sort }) => ({ name, className, sort })),
						]}
					>
						{rows.map((row) => (
							<tr key={row.id} data-row={row.id} data-selected={chosen.has(row.id) || undefined}>
								<td className="w-px pr-0">
									<Box
										label={`Select ${nameOf(row)}`}
										checked={chosen.has(row.id)}
										onChange={() => choose(row.id)}
									/>
								</td>
								{shown.map(({ name, className = "", cellClass = "", cell }) => (
									<td key={name} className={`${className} ${cellClass}`}>
										{cell(row)}
									</td>
								))}
							</tr>
						))}
					</Table>
				</ContextMenu.Trigger>
				{pointed && (
					<ContextMenu.Portal>
						<ContextMenu.Positioner className="z-20">
							<ContextMenu.Popup className={MENU}>
								{addressOf && <LinkItems address={addressOf(pointed)} />}
								<ContextMenu.Item className={MENU_ITEM} onClick={() => copy(nameOf(pointed))}>
									<Copy aria-hidden />
									Copy name
								</ContextMenu.Item>
								<ContextMenu.Item className={MENU_ITEM} onClick={() => choose(pointed.id)}>
									<SquareCheck aria-hidden />
									{chosen.has(pointed.id) ? "Remove from selection" : "Select"}
								</ContextMenu.Item>
							</ContextMenu.Popup>
						</ContextMenu.Positioner>
					</ContextMenu.Portal>
				)}
			</ContextMenu.Root>
		</>
	);
}

/** The menu takes the place of the one of the browser, so it has what people look for there. */
function LinkItems({ address }: { address: string }) {
	const { history } = useRouter();
	return (
		<>
			<ContextMenu.Item className={MENU_ITEM} onClick={() => history.push(address)}>
				<SquareArrowOutUpRight aria-hidden />
				Open
			</ContextMenu.Item>
			<ContextMenu.LinkItem
				className={MENU_ITEM}
				closeOnClick
				href={address}
				target="_blank"
				rel="noreferrer"
			>
				<ExternalLink aria-hidden />
				Open in a new tab
			</ContextMenu.LinkItem>
			<ContextMenu.Separator className={MENU_LINE} />
			<ContextMenu.Item
				className={MENU_ITEM}
				onClick={() => copy(new URL(address, window.location.href).href)}
			>
				<Link2 aria-hidden />
				Copy link
			</ContextMenu.Item>
		</>
	);
}

type ColumnsProps = {
	names: string[];
	hidden: ReadonlySet<string>;
	onToggle: (name: string) => void;
};

function ColumnsMenu({ names, hidden, onToggle }: ColumnsProps) {
	return (
		<Menu.Root>
			<Menu.Trigger render={<Button variant="ghost" size="sm" className="text-xs" />}>
				<SlidersHorizontal aria-hidden />
				Columns
			</Menu.Trigger>
			<Menu.Portal>
				<Menu.Positioner align="end" sideOffset={4} collisionPadding={8} className="z-20">
					<Menu.Popup className={MENU}>
						{names.map((name) => (
							<Menu.CheckboxItem
								key={name}
								checked={!hidden.has(name)}
								onCheckedChange={() => onToggle(name)}
								className={MENU_ITEM}
							>
								<span className="flex-1">{name}</span>
								<Menu.CheckboxItemIndicator>
									<Check aria-hidden />
								</Menu.CheckboxItemIndicator>
							</Menu.CheckboxItem>
						))}
					</Menu.Popup>
				</Menu.Positioner>
			</Menu.Portal>
		</Menu.Root>
	);
}

type BoxProps = { label: string; checked: boolean; partly?: boolean; onChange: () => void };

const Box = ({ label, checked, partly = false, onChange }: BoxProps) => (
	<input
		type="checkbox"
		aria-label={label}
		checked={checked}
		ref={(box) => {
			if (box) {
				box.indeterminate = partly;
			}
		}}
		onChange={onChange}
		className="block size-3.5 accent-primary"
	/>
);

type SmallProps = { icon: LucideIcon; onClick: () => void; children: string };

const Small = ({ icon: Icon, onClick, children }: SmallProps) => (
	<Button variant="ghost" size="sm" className="text-xs" onClick={onClick}>
		<Icon aria-hidden />
		{children}
	</Button>
);

/** Refused only when the page has lost the focus, and then there is nobody to tell. */
const copy = (text: string) => void navigator.clipboard?.writeText(text).catch(() => {});

/** This browser remembers which columns somebody does not want. */
function useHidden(label: string) {
	const [text, change] = usePersisted(`columns:${label}`);
	const hidden = new Set(text?.split("|"));
	const toggle = (name: string) => {
		if (!hidden.delete(name)) {
			hidden.add(name);
		}
		change(hidden.size > 0 ? [...hidden].join("|") : null);
	};
	return { hidden, toggle };
}

const rowsText = (count: number) => (count === 1 ? "1 row" : `${count} rows on this page`);
