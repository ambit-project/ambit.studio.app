import { ApiError, type Problem } from "#/api/ApiError";

/** Every call of the generated client goes through here. The browser adds the session cookie by itself. */
export async function request<T>(url: string, options?: RequestInit): Promise<T> {
	const response = await fetch(url, options);
	const type = response.headers.get("Content-Type") ?? "";
	const body = type.includes("json") ? await response.json() : null;
	if (!response.ok) {
		throw new ApiError(response.status, body as Problem | null);
	}
	return body as T;
}
