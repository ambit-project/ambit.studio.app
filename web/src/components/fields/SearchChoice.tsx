import { Combobox } from "@base-ui/react/combobox";
import { type QueryKey, useQuery } from "@tanstack/react-query";
import { ChevronDown } from "lucide-react";
import { type ReactNode, useEffect, useRef, useState } from "react";
import { errorText } from "#/api/ApiError";
import { Field, type FieldTexts } from "#/components/fields/Field";
import { usePaused } from "#/components/fields/usePaused";
import { useMarkTyped } from "#/components/forms/FormDialog";
import { CONTROL } from "#/components/ui/control";

type Props<T> = FieldTexts & {
	/** The name of the field in the request, by which a form finds it. */
	name: string;
	/** What a person may look for, e.g. "Name or tax number". */
	placeholder: string;
	/** Nothing when what was chosen no longer agrees with the text. */
	onChoose: (item: T | null) => void;
	/** Without a text it finds the first ones. */
	query: (text: string) => { queryKey: QueryKey; queryFn: () => Promise<T[]> };
	nameOf: (item: T) => string;
	/** What the list is before anything is typed, when it is not simply the first ones. */
	suggests?: string;
	/** The person has just asked for the choices, e.g. with a button in this place. */
	startOpen?: boolean;
	/** One item on the list. */
	children: (item: T) => ReactNode;
};

/** A choice from more things than a select can hold. The database looks for them while the person types. */
export function SearchChoice<T extends { id: string }>({
	name,
	placeholder,
	onChoose,
	query,
	nameOf,
	suggests,
	startOpen = false,
	children,
	...texts
}: Props<T>) {
	const [open, setOpen] = useState(startOpen);
	const [chosen, setChosen] = useState<T | null>(null);
	const [typed, setTyped] = useState("");
	const markTyped = useMarkTyped();
	const input = useRef<HTMLInputElement>(null);
	useEffect(() => {
		if (startOpen) {
			input.current?.focus();
		}
	}, [startOpen]);
	// The name of the chosen one is not something to look for.
	const wanted = chosen && typed === nameOf(chosen) ? "" : typed.trim();
	const searched = usePaused(wanted);
	const found = useQuery({ ...query(searched), enabled: open, staleTime: 5_000 });
	// Earlier results are not shown in the meantime, because Enter would choose something not looked for.
	const items = searched === wanted && !found.isFetching ? found.data : undefined;

	const choose = (item: T | null) => {
		setChosen(item);
		onChoose(item);
		markTyped();
	};

	return (
		<Combobox.Root
			items={items ?? []}
			filter={null}
			autoHighlight
			value={chosen}
			onValueChange={choose}
			itemToStringLabel={nameOf}
			isItemEqualToValue={(item, other) => item.id === other.id}
			open={open}
			onOpenChange={setOpen}
			inputValue={typed}
			onInputValueChange={(text, { reason }) => {
				setTyped(text);
				if (reason === "input-change" && chosen && text !== nameOf(chosen)) {
					choose(null);
				}
			}}
		>
			<Field {...texts}>
				{(control) => (
					<div className="relative w-full">
						<Combobox.Input
							{...control}
							ref={input}
							name={name}
							placeholder={placeholder}
							maxLength={100}
							onKeyDown={(event) => {
								// Pressed before there is anything to choose, it would send the form.
								if (event.key === "Enter" && open && !items?.length) {
									event.preventDefault();
									event.preventBaseUIHandler();
								}
							}}
							className={`${CONTROL} pr-9 pl-2.5 placeholder:text-muted-foreground`}
						/>
						<Combobox.Trigger
							aria-label={`Show choices: ${texts.label}`}
							className="absolute inset-y-0 right-0 grid w-9 place-items-center text-muted-foreground"
						>
							<ChevronDown className="size-4" aria-hidden />
						</Combobox.Trigger>
					</div>
				)}
			</Field>
			<Combobox.Portal>
				<Combobox.Positioner sideOffset={4} className="z-10">
					<Combobox.Popup
						aria-busy={!items && !found.error}
						className="max-h-[min(var(--available-height),20rem)] w-(--anchor-width) overflow-y-auto overscroll-contain rounded-md border bg-popover py-1 shadow-dialog outline-none"
					>
						{/* Always there, so a screen reader hears each change. */}
						<Combobox.Status className="px-2.5 text-muted-foreground">
							{found.error
								? errorText(found.error)
								: statusOf(items, wanted === "" ? suggests : undefined)}
						</Combobox.Status>
						<Combobox.List>
							{(item: T) => (
								<Combobox.Item
									key={item.id}
									value={item}
									className="cursor-default px-2.5 py-1.5 outline-none select-none data-highlighted:bg-accent"
								>
									{children(item)}
								</Combobox.Item>
							)}
						</Combobox.List>
					</Combobox.Popup>
				</Combobox.Positioner>
			</Combobox.Portal>
		</Combobox.Root>
	);
}

const statusOf = (items: unknown[] | undefined, suggests: string | undefined) =>
	!items ? "Searching…" : items.length === 0 ? "Nothing found." : suggests;
