import { readFileSync } from "node:fs";
import { expect, test } from "vitest";
import { PERMISSIONS } from "#/features/auth/permissions";

// The page without access says who has the permission, so it must not differ from the database.
test("permissions and roles are the same as in the database", () => {
	const sql = readFileSync("../db/changelog/auth/tables/20261230-01-create-users.sql", "utf8");
	const rows = sql.split("insert into auth.role_permissions")[1]?.split(";")[0] ?? "";
	const inDatabase = [...rows.matchAll(/\('(\w+)', '([\w.]+)'\)/g)].map(
		([, role, permission]) => `${permission} ${role}`,
	);
	const here = Object.entries(PERMISSIONS).flatMap(([permission, { roles }]) =>
		roles.map((role) => `${permission} ${role}`),
	);
	expect(here.sort()).toEqual(inDatabase.sort());
});
