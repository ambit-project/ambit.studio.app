/** What ends a sentence, or closes a bracket around an address, does not belong to the address. */
const ADDRESS = /https?:\/\/[^\s<>"]*[^\s<>"'.,;:!?)\]]/gi;

/** Cuts a text into ordinary parts and addresses. Only http and https, so a text can never run a script. */
export function splitLinks(text: string) {
	const parts: { text: string; link: boolean; start: number }[] = [];
	let end = 0;
	const add = (start: number, stop: number, link: boolean) =>
		stop > start && parts.push({ text: text.slice(start, stop), link, start });
	for (const { 0: address, index } of text.matchAll(ADDRESS)) {
		add(end, index, false);
		end = index + address.length;
		add(index, end, URL.canParse(address));
	}
	add(end, text.length, false);
	return parts;
}
