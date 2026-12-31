import { ACTION_KINDS } from "#/components/data/actionKinds";
import { day, dayAndTime } from "#/components/data/dates";
import { cents } from "#/components/data/numbers";
import { dayText } from "#/components/moments/days";
import { KINDS as TASK_KINDS } from "#/features/activities/kinds";
import { shortId } from "#/features/audit/changes";
import { ROLES } from "#/features/auth/roles";
import { STAGES } from "#/features/leads/stages";
import {
	CHANNELS,
	KINDS as REQUEST_KINDS,
	STATUSES as REQUEST_STATUSES,
} from "#/features/marketing/requests";
import { FILE_KINDS, sizeText } from "#/features/marketing/results/results";
import { STATUSES as OFFER_STATUSES } from "#/features/offers/statuses";
import {
	BILLING,
	KINDS as SERVICE_KINDS,
	SERVICE_STATUSES,
} from "#/features/projects/services/services";
import { STATUSES as PROJECT_STATUSES } from "#/features/projects/statuses";
import { STATUSES as PROSPECT_STATUSES, TEMPERATURES } from "#/features/prospects/prospects";

type Codes = Record<string, string | { name: string }>;

/** Words for the codes, by the table and the column. */
const CODES: Record<string, Codes> = {
	"auth.user_roles.role": ROLES,
	"billing.invoices.kind": { invoice: "Invoice", correction: "Correction" },
	"crm.activities.kind": TASK_KINDS,
	"crm.leads.stage": STAGES,
	"crm.offers.status": OFFER_STATUSES,
	"crm.prospects.status": PROSPECT_STATUSES,
	"crm.prospects.temperature": TEMPERATURES,
	"crm.sales_actions.kind": ACTION_KINDS,
	"delivery.project_services.billing": BILLING,
	"delivery.project_services.kind": SERVICE_KINDS,
	"delivery.project_services.status": SERVICE_STATUSES,
	"delivery.projects.status": PROJECT_STATUSES,
	"marketing.request_files.content_type": FILE_KINDS,
	"marketing.requests.channel": CHANNELS,
	"marketing.requests.kind": REQUEST_KINDS,
	"marketing.requests.status": REQUEST_STATUSES,
};

const PEOPLE = new Set([
	"assignee_id",
	"manager_id",
	"ordered_by",
	"owner_id",
	"responsible_id",
	"taker_id",
	"user_id",
]);

const MONEY = new Set(["amount", "estimated_value", "gross", "net", "net_price", "vat"]);

/**
 * A value as people read it. The database gives only what was written, so an id of something else than a person stays
 * an id: its name is in another area.
 */
export function valueText(
	table: string,
	column: string,
	value: unknown,
	people: ReadonlyMap<string, string> | undefined,
): string {
	if (typeof value === "boolean") {
		return value ? "Yes" : "No";
	}
	if (typeof value === "object") {
		return JSON.stringify(value);
	}
	const text = String(value);
	const code = CODES[`${table}.${column}`]?.[text];
	if (code) {
		return typeof code === "string" ? code : code.name;
	}
	if (PEOPLE.has(column)) {
		return people?.get(text) ?? shortId(text);
	}
	if (table === "marketing.request_files" && column === "size") {
		return sizeText(Number(value));
	}
	if (MONEY.has(column) && Number.isFinite(Number(value))) {
		return cents(Number(value));
	}
	if (/^\d{4}-\d{2}-\d{2}$/.test(text)) {
		return dayText(text);
	}
	if (/^\d{4}-\d{2}-\d{2}T[\d:.]+(Z|[+-]\d{2}:\d{2})$/.test(text)) {
		return column === "client_since" ? day(text) : dayAndTime(text);
	}
	return text;
}
