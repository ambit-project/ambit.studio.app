import { defineConfig } from "orval";

const output = process.env.API_OUTPUT ?? "./src/api/generated";

export default defineConfig({
	gateway: {
		input: { target: "./openapi/gateway.json" },
		output: {
			mode: "split",
			client: "fetch",
			target: `${output}/gateway/endpoints.ts`,
			schemas: `${output}/gateway/models`,
			clean: true,
			override: {
				mutator: { path: "./src/api/client.ts", name: "request" },
				fetch: { includeHttpResponseReturnType: false },
			},
		},
	},
});
