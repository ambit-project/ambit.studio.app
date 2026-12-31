import { useEffect, useSyncExternalStore } from "react";
import { usePersisted } from "#/components/storage/usePersisted";

const SYSTEM = "(prefers-color-scheme: dark)";

function subscribe(listener: () => void) {
	const system = matchMedia(SYSTEM);
	system.addEventListener("change", listener);
	return () => system.removeEventListener("change", listener);
}

/** Like the system, until somebody chooses. public/theme.js reads the same key before the first paint. */
export function useDarkTheme() {
	const [choice, change] = usePersisted("theme");
	const systemIsDark = useSyncExternalStore(subscribe, () => matchMedia(SYSTEM).matches);
	const isDark = choice === "dark" || (choice !== "light" && systemIsDark);
	return [isDark, (dark: boolean) => change(dark ? "dark" : "light")] as const;
}

/** Keeps the page in its theme, also when the system or another tab changes it. Once for the whole application. */
export function useApplyTheme() {
	const [isDark] = useDarkTheme();
	useEffect(() => {
		document.documentElement.classList.toggle("dark", isDark);
	}, [isDark]);
}
