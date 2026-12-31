import type { Columns } from "#/components/history/changes";
import { COMPANY_COLUMNS } from "#/features/companies/history/companyColumns";
import { LEAD_COLUMNS } from "#/features/leads/history/leadColumns";
import {
	FILE_COLUMNS,
	LINK_COLUMNS,
	REQUEST_COLUMNS,
} from "#/features/marketing/history/requestColumns";
import { OFFER_COLUMNS } from "#/features/offers/offerColumns";
import { PROJECT_COLUMNS } from "#/features/projects/history/projectColumns";
import { PROSPECT_COLUMNS } from "#/features/prospects/history/prospectColumns";

type Table = { name: string; columns: Columns };

/** Every table with a history, as in db/followed-columns.json, with words for people. */
export const TABLES: Record<string, Table> = {
	"auth.api_keys": {
		name: "API key",
		columns: {
			name: "Name",
			beginning: "Beginning",
			permission: "Can do",
			valid_until: "Valid until",
			revoked_at: "Revoked",
		},
	},
	"auth.personal_keys": {
		name: "Key for an agent",
		columns: {
			name: "Name",
			user_id: "Person",
			beginning: "Beginning",
			is_read_only: "Only reads",
			valid_until: "Valid until",
			revoked_at: "Revoked",
		},
	},
	"auth.users": {
		name: "Account",
		columns: {
			name: "Name",
			login: "Login",
			is_active: "Active",
			must_change_password: "Must change password",
		},
	},
	"auth.user_roles": { name: "Role of an account", columns: { role: "Role" } },
	"billing.client_terms": {
		name: "Terms of a client",
		columns: { payment_days: "Days to pay" },
	},
	"billing.invoices": {
		name: "Invoice",
		columns: {
			number: "Number",
			kind: "Kind",
			client_id: "Client",
			corrected_invoice_id: "Corrects",
			reason: "Reason",
			issued_on: "Issued",
			due_on: "Due",
			net: "Net",
			vat: "VAT",
			gross: "Gross",
			currency_code: "Currency",
		},
	},
	"billing.payments": {
		name: "Payment",
		columns: {
			client_id: "Client",
			title: "Title",
			amount: "Amount",
			currency_code: "Currency",
			received_on: "Received",
			withdrawn_at: "Withdrawn",
			withdrawn_reason: "Withdrawn because",
		},
	},
	"billing.sellers": {
		name: "Our company",
		columns: {
			name: "Name",
			tax_id: "Tax number",
			address: "Address",
			bank_account: "Bank account",
		},
	},
	"billing.skipped_charges": { name: "Skipped charge", columns: { reason: "Reason" } },
	"crm.activities": {
		name: "Task",
		columns: {
			title: "Title",
			kind: "Kind",
			company_id: "Company",
			lead_id: "Lead",
			assignee_id: "Assigned to",
			starts_at: "Starts",
			ends_at: "Ends",
			done_at: "Done",
		},
	},
	"crm.companies": { name: "Company", columns: COMPANY_COLUMNS },
	"crm.contacts": {
		name: "Contact",
		columns: {
			name: "Name",
			company_id: "Company",
			position: "Position",
			phone: "Phone",
			email: "Email",
		},
	},
	"crm.leads": { name: "Lead", columns: LEAD_COLUMNS },
	"crm.offers": { name: "Offer", columns: OFFER_COLUMNS },
	"crm.prospects": { name: "Prospect", columns: PROSPECT_COLUMNS },
	"crm.sales_actions": {
		name: "Sales action",
		columns: {
			kind: "Kind",
			company_id: "Company",
			lead_id: "Lead",
			activity_id: "Task",
			user_id: "Done by",
			happened_at: "When",
			comment: "Comment",
		},
	},
	"delivery.project_services": {
		name: "Service",
		columns: {
			name: "Name",
			kind: "Kind",
			project_id: "Project",
			domain_name: "Domain",
			status: "Status",
			net_price: "Net price",
			currency_code: "Currency",
			billing: "Paid",
			renews_on: "Renews",
		},
	},
	"delivery.projects": { name: "Project", columns: PROJECT_COLUMNS },
	"marketing.request_files": { name: "File of a request", columns: FILE_COLUMNS },
	"marketing.request_links": { name: "Link of a request", columns: LINK_COLUMNS },
	"marketing.requests": { name: "Request", columns: REQUEST_COLUMNS },
};

export const TABLE_OPTIONS = Object.entries(TABLES)
	.map(([value, { name }]) => ({ value, name }))
	.sort((one, other) => one.name.localeCompare(other.name, "en"));

/** A table that is new in the database is shown under its own name. */
export const tableOf = (code: string): Table => TABLES[code] ?? { name: code, columns: {} };
