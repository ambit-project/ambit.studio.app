import tailwindcss from "@tailwindcss/vite";
import { tanstackRouter } from "@tanstack/router-plugin/vite";
import react from "@vitejs/plugin-react";
import { defineConfig } from "vitest/config";

const gateway = process.env.GATEWAY_URL ?? "http://localhost:7510";

export default defineConfig({
	// The router must come before React.
	plugins: [tanstackRouter({ target: "react", autoCodeSplitting: true }), react(), tailwindcss()],
	// The security policy of the gateway allows no fonts inside of styles.
	build: { assetsInlineLimit: 0 },
	test: { include: ["src/**/*.test.ts"] },
	server: {
		proxy: {
			// The page with the description of the API, and what it reads.
			"/scalar": gateway,
			"/openapi": gateway,
			"/api": {
				target: gateway,
				// The gateway accepts changes only from its own pages, and here Vite stands in for it.
				configure: (proxy) =>
					proxy.on("proxyReq", (request) => request.setHeader("Origin", gateway)),
			},
		},
	},
});
