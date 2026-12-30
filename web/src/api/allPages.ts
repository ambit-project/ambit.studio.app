type Page<T> = { items: T[]; next: string | null };

/** Every page of a list, for a choice where nobody may be missing. Only for lists that stay short enough to choose from. */
export async function allPages<T>(read: (after: string | undefined) => Promise<Page<T>>) {
	const all: T[] = [];
	let after: string | undefined;
	do {
		const { items, next } = await read(after);
		all.push(...items);
		after = next ?? undefined;
	} while (after);
	return all;
}
