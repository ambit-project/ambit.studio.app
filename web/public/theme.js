// Runs before the first paint, so a dark page never flashes white. The security policy allows no script inside of the page.
// src/components/theme/useTheme.ts keeps the choice under the same name.
(() => {
	let choice = null;
	try {
		choice = localStorage.getItem("theme");
	} catch {
		// Without storage the page follows the system.
	}
	const dark =
		choice === "dark" || (choice !== "light" && matchMedia("(prefers-color-scheme: dark)").matches);
	document.documentElement.classList.toggle("dark", dark);
})();
