import { defineConfig } from "orval";

const output = process.env.API_OUTPUT ?? "./src/api/generated";

/** One client for each description in openapi/, which a test in .NET keeps up to date. */
const clientOf = (name: string) => ({
	input: { target: `./openapi/${name}.json` },
	output: {
		mode: "split" as const,
		client: "fetch" as const,
		target: `${output}/${name}/endpoints.ts`,
		schemas: `${output}/${name}/models`,
		clean: true,
		override: {
			mutator: { path: "./src/api/client.ts", name: "request" },
			fetch: { includeHttpResponseReturnType: false },
		},
	},
});

export default defineConfig({
	gateway: clientOf("gateway"),
	crm: clientOf("crm"),
	presales: clientOf("presales"),
	delivery: clientOf("delivery"),
	billing: clientOf("billing"),
	marketing: clientOf("marketing"),
	jobs: clientOf("jobs"),
	audit: clientOf("audit"),
});
