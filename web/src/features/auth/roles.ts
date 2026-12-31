import type { AccountRole } from "#/api/generated/gateway/models";

export const ROLES: Record<AccountRole, { name: string; about: string }> = {
	sales: { name: "Sales", about: "Companies, own leads and own calendar." },
	sales_manager: { name: "Sales manager", about: "The same for the whole team, and the reports." },
	delivery: { name: "Delivery", about: "Projects, services and renewals." },
	accountant: { name: "Accountant", about: "Invoices and payments." },
	marketing: { name: "Marketing", about: "Campaigns and posts that sales orders." },
	presales: {
		name: "Pre-sales",
		about: "Finds companies for sales. Does not see companies and leads.",
	},
	admin: { name: "Administrator", about: "Accounts of people." },
};

export const ROLE_CODES = Object.keys(ROLES) as AccountRole[];

export const roleNames = (roles: AccountRole[]) =>
	ROLE_CODES.filter((role) => roles.includes(role))
		.map((role) => ROLES[role].name)
		.join(", ");
