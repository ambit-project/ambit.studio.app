import { useRef, useState } from "react";
import { errorText } from "#/api/ApiError";
import { sendFile, useRefreshMarketing } from "#/features/marketing/results/resultQueries";
import { MAX_BYTES } from "#/features/marketing/results/results";

export type Upload = {
	id: string;
	name: string;
	/** From 0 to 1. */
	sent: number;
	/** Why this one failed. The others go on. */
	error?: string;
};

/** Fewer than the gateway takes from one person, so another tab can send something too. */
const AT_ONCE = 2;

type Waiting = { id: string; file: File };

/** Files on their way. One that has arrived is not here any more, because the list has it. */
export function useUploads(requestId: string) {
	const [uploads, setUploads] = useState<Upload[]>([]);
	const refresh = useRefreshMarketing();
	const waiting = useRef<Waiting[]>([]);
	const running = useRef(0);

	const change = (id: string, values: Partial<Upload>) =>
		setUploads((all) => all.map((one) => (one.id === id ? { ...one, ...values } : one)));
	const dismiss = (id: string) => setUploads((all) => all.filter((one) => one.id !== id));

	const send = async ({ id, file }: Waiting) => {
		const mistake = await mistakeIn(file);
		if (mistake) {
			return change(id, { error: mistake });
		}
		try {
			await sendFile(requestId, file, (sent) => change(id, { sent }));
			await refresh();
			dismiss(id);
		} catch (error) {
			change(id, { error: errorText(error) });
			await refresh();
		}
	};

	const next = () => {
		while (running.current < AT_ONCE) {
			const one = waiting.current.shift();
			if (!one) {
				return;
			}
			running.current++;
			void send(one).finally(() => {
				running.current--;
				next();
			});
		}
	};

	const add = (files: Iterable<File>) => {
		const added = [...files].map((file) => ({ id: crypto.randomUUID(), file }));
		waiting.current.push(...added);
		setUploads((all) => [
			...all,
			...added.map(({ id, file }) => ({ id, name: file.name, sent: 0 })),
		]);
		next();
	};

	return { uploads, add, dismiss };
}

/** What can be told without sending it. The gateway checks everything again. */
async function mistakeIn(file: File) {
	if (file.size > MAX_BYTES) {
		return "This file has more than 10 MB.";
	}
	try {
		// A folder that was dropped looks like a file until somebody reads it.
		const start = await file.slice(0, 1).arrayBuffer();
		return start.byteLength === 0 ? "This file is empty." : undefined;
	} catch {
		return "This cannot be read. Folders cannot be added, only files.";
	}
}
