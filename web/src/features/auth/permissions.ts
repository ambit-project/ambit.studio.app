import type { AccountRole } from "#/api/generated/gateway/models";

/** As in auth.role_permissions, with words for people. */
export const PERMISSIONS = {
	"accounts.manage": { name: "Manage accounts of people", roles: ["admin"] },
	"billing.manage": { name: "Change invoices", roles: ["accountant"] },
	"billing.view": { name: "See invoices", roles: ["sales_manager", "accountant"] },
	"companies.manage": { name: "Change companies", roles: ["sales", "sales_manager"] },
	"crm.view": { name: "See sales", roles: ["sales", "sales_manager"] },
	"delivery.view": { name: "See projects", roles: ["sales_manager", "delivery"] },
	"leads.all": { name: "See leads of everybody", roles: ["sales_manager"] },
	"leads.manage": { name: "Change leads", roles: ["sales", "sales_manager"] },
	"projects.manage": { name: "Change projects", roles: ["delivery"] },
} as const satisfies Record<string, { name: string; roles: AccountRole[] }>;

export type Permission = keyof typeof PERMISSIONS;
