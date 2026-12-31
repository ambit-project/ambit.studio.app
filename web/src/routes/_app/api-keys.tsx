import { createFileRoute } from "@tanstack/react-router";
import { ApiKeysPage } from "#/features/api-keys/ApiKeysPage";

export const Route = createFileRoute("/_app/api-keys")({
	staticData: { title: "API keys", group: "Administration", permission: "api_keys.manage" },
	component: ApiKeysPage,
});
