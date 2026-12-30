/** The first match wins: many browsers also give the names of others. */
const BROWSERS = [
	["Edge", /Edg(?:e|A|iOS)?\//],
	["Opera", /OPR\//],
	["Samsung Internet", /SamsungBrowser\//],
	["Firefox", /(?:Firefox|FxiOS)\//],
	["Chrome", /(?:Chrome|CriOS|HeadlessChrome)\//],
	["Safari", /Safari\//],
] as const;

const SYSTEMS = [
	["iPhone", /iPhone/],
	["iPad", /iPad/],
	["Android", /Android/],
	["Windows", /Windows/],
	["macOS", /Macintosh/],
	["ChromeOS", /CrOS/],
	["Linux", /Linux/],
] as const;

/** For example "Chrome on Windows", from what the browser says about itself. */
export function browserName(text: string | null) {
	if (!text) {
		return "Unknown browser";
	}
	const browser = BROWSERS.find(([, pattern]) => pattern.test(text))?.[0];
	const system = SYSTEMS.find(([, pattern]) => pattern.test(text))?.[0];
	// Not a browser, e.g. a script. Its own words say the most.
	if (!browser) {
		return system ? `Unknown browser on ${system}` : text.slice(0, 40);
	}
	return system ? `${browser} on ${system}` : browser;
}
