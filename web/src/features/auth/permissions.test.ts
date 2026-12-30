import { readdirSync, readFileSync } from "node:fs";
import { expect, test } from "vitest";
import { PERMISSIONS } from "#/features/auth/permissions";

// The page without access says who has the permission, so it must not differ from the database.
test("permissions and roles are the same as in the database", () => {
	const folder = "../db/changelog/auth/tables";
	const rows = readdirSync(folder)
		.map((file) => readFileSync(`${folder}/${file}`, "utf8"))
		.flatMap((sql) => sql.split("insert into auth.role_permissions").slice(1))
		.map((insert) => insert.split(";")[0])
		.join();
	const inDatabase = [...rows.matchAll(/\('(\w+)', '([\w.]+)'\)/g)].map(
		([, role, permission]) => `${permission} ${role}`,
	);
	const here = Object.entries(PERMISSIONS).flatMap(([permission, { roles }]) =>
		roles.map((role) => `${permission} ${role}`),
	);
	expect(here.sort()).toEqual(inDatabase.sort());
});
