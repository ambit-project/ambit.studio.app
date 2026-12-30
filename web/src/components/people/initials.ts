/** Of the first and the last word, so a middle name does not count. */
export function initialsOf(name: string) {
	const words = name.trim().split(/\s+/);
	const letters = [words[0], words.length > 1 ? words.at(-1) : undefined];
	// Not word[0], which would cut some letters in half.
	return letters.map((word) => [...(word ?? "")][0]?.toUpperCase() ?? "").join("");
}
