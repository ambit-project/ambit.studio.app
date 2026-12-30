import { useEffect, useState } from "react";

/** The value after a short pause in typing. */
export function usePaused<T extends string | number | null>(value: T) {
	const [paused, setPaused] = useState(value);
	useEffect(() => {
		const pause = setTimeout(() => setPaused(value), 250);
		return () => clearTimeout(pause);
	}, [value]);
	return paused;
}
