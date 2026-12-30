import { ApiError } from "#/api/ApiError";

/** Key of the query about the signed-in person. */
export const ME_KEY = ["me"] as const;

export function isSignedOut(error: unknown) {
	return error instanceof ApiError && error.status === 401;
}

/**
 * The session ended while the page was open. Loading the sign-in page anew also clears everything the page remembers.
 * On the pages for signing in the same answer means a wrong password.
 */
export function leaveWhenSignedOut(error: unknown) {
	const { pathname, search, hash } = window.location;
	if (isSignedOut(error) && !["/sign-in", "/quicklogin"].includes(pathname)) {
		const params = new URLSearchParams({ redirect: pathname + search + hash, reason: "expired" });
		window.location.replace(`/sign-in?${params}`);
	}
}
