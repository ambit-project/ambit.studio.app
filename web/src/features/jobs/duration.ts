/** Short work in milliseconds, longer in seconds and minutes. */
export function duration(milliseconds: number) {
	if (milliseconds < 1000) {
		return `${milliseconds} ms`;
	}
	// Rounded first, so that 59.96 s is a minute and not "60.0 s".
	const tenths = Math.round(milliseconds / 100);
	if (tenths < 600) {
		return `${(tenths / 10).toFixed(1)} s`;
	}
	const seconds = Math.round(milliseconds / 1000);
	return `${Math.floor(seconds / 60)} min ${seconds % 60} s`;
}
