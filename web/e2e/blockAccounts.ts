import { chromium, type FullConfig } from "@playwright/test";
import { signIn } from "./people";

type Account = { id: string; login: string; isActive: boolean; rowVersion: number };

/** Blocks people added by this run. Otherwise reports and choices would have more of them after each run. */
export default async function blockAccounts({ projects }: FullConfig) {
	const browser = await chromium.launch();
	try {
		const page = await browser.newPage({ baseURL: projects[0]?.use.baseURL });
		await page.goto("/accounts");
		await signIn(page);
		await page.getByRole("button", { name: "New account" }).waitFor();
		const accounts: Account[] = await (await page.request.get("/api/accounts")).json();
		const ours = `e2e-${process.env.E2E_RUN}-`;
		for (const { id, login, isActive, rowVersion } of accounts) {
			if (isActive && login.startsWith(ours)) {
				const answer = await page.request.post(`/api/accounts/${id}/block`, {
					data: { rowVersion },
					// As from a page of the system. The gateway refuses changes from elsewhere.
					headers: { Origin: new URL(page.url()).origin },
				});
				if (!answer.ok()) {
					throw new Error(`${login} was not blocked: ${answer.status()}`);
				}
			}
		}
	} finally {
		await browser.close();
	}
}
