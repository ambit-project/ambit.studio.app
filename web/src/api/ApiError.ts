/** What the API says about a refusal. The texts come from the database, ready for a person. */
export type Problem = {
	detail?: string | null;
	/** SQLSTATE of a rule in the database, e.g. U1901. */
	dbError?: string;
	/** Texts by the name of the field in the request. */
	errors?: Record<string, string[]>;
};

export class ApiError extends Error {
	readonly status: number;
	readonly problem: Problem | null;

	constructor(status: number, problem: Problem | null) {
		super(problem?.detail ?? `The API answered ${status}`);
		this.name = "ApiError";
		this.status = status;
		this.problem = problem;
	}
}

/** Somebody saved a newer version in the meantime. */
export function isStale(error: unknown) {
	return error instanceof ApiError && error.problem?.dbError === "U1901";
}

/** Only refusals have texts for people. A failure says nothing about its cause. */
export function errorText(error: unknown) {
	if (!(error instanceof ApiError)) {
		return "There is no connection to the server. Check the network and try again.";
	}
	if (error.problem?.detail) {
		return error.problem.detail;
	}
	const first = Object.values(error.problem?.errors ?? {})[0]?.[0];
	if (first) {
		return first;
	}
	if (error.status === 403) {
		return "You are not allowed to do this.";
	}
	if (error.status === 404) {
		return "This does not exist any more.";
	}
	return "Something went wrong. Try again in a moment.";
}
