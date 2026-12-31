import { useCallback, useSyncExternalStore } from "react";

const listeners = new Set<() => void>();

function read(key: string) {
	try {
		return localStorage.getItem(key);
	} catch {
		// Some browsers refuse it in a private window.
		return null;
	}
}

function subscribe(listener: () => void) {
	listeners.add(listener);
	// Another tab has changed it.
	window.addEventListener("storage", listener);
	return () => {
		listeners.delete(listener);
		window.removeEventListener("storage", listener);
	};
}

/** A small choice of this browser about how things look. Nothing of the company is kept here. */
export function usePersisted(key: string) {
	const value = useSyncExternalStore(subscribe, () => read(key));
	const change = useCallback(
		(next: string | null) => {
			try {
				if (next === null) {
					localStorage.removeItem(key);
				} else {
					localStorage.setItem(key, next);
				}
			} catch {
				// Then it is as before after the page is loaded anew.
			}
			for (const listener of listeners) {
				listener();
			}
		},
		[key],
	);
	return [value, change] as const;
}
