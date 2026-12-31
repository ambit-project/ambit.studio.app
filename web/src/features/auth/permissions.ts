import type { AccountRole } from "#/api/generated/gateway/models";

/** As in auth.role_permissions, with words for people. */
export const PERMISSIONS = {
	"accounts.manage": { name: "Manage accounts of people", roles: ["admin"] },
	"api_keys.manage": { name: "Manage keys for programs", roles: ["admin"] },
	"audit.view": { name: "See the history of changes", roles: ["admin"] },
	"billing.manage": { name: "Change invoices", roles: ["accountant"] },
	"billing.view": { name: "See invoices", roles: ["sales_manager", "accountant"] },
	"companies.manage": { name: "Change companies", roles: ["sales", "sales_manager"] },
	"crm.view": { name: "See sales", roles: ["sales", "sales_manager"] },
	"delivery.view": { name: "See projects", roles: ["sales_manager", "delivery"] },
	"jobs.manage": { name: "Try background tasks again", roles: ["admin"] },
	"jobs.view": { name: "See background tasks", roles: ["admin"] },
	"leads.all": { name: "See leads of everybody", roles: ["sales_manager"] },
	"leads.manage": { name: "Change leads", roles: ["sales", "sales_manager"] },
	"marketing.accept_all": { name: "Decide about requests of everybody", roles: ["sales_manager"] },
	"marketing.order": { name: "Order campaigns and posts", roles: ["sales", "sales_manager"] },
	"marketing.view": {
		name: "See requests for marketing",
		roles: ["sales", "sales_manager", "marketing"],
	},
	"marketing.work": { name: "Make campaigns and posts", roles: ["marketing"] },
	"prospects.add": { name: "Add prospects", roles: ["presales"] },
	"prospects.take": { name: "Take prospects", roles: ["sales", "sales_manager"] },
	"prospects.view": { name: "See prospects", roles: ["sales", "sales_manager", "presales"] },
	"projects.manage": { name: "Change projects", roles: ["delivery"] },
} as const satisfies Record<string, { name: string; roles: AccountRole[] }>;

export type Permission = keyof typeof PERMISSIONS;
