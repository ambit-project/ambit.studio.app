import { money, toAmount } from "#/components/data/money";
import { addMonths } from "#/components/moments/days";

/** As in delivery.project_services. */
export const KINDS: Record<string, string> = {
	software: "Software",
	it_service: "IT service",
	cloud: "Cloud",
	domain: "Domain",
};

export const BILLING: Record<string, string> = {
	one_time: "Once",
	monthly: "Monthly",
	yearly: "Yearly",
};

export const SERVICE_STATUSES = {
	active: { name: "Active", tone: "info" },
	finished: { name: "Finished", tone: "success" },
	cancelled: { name: "Cancelled", tone: "neutral" },
} as const;

const PERIODS: Record<string, string> = { monthly: " / month", yearly: " / year" };

type Price = { netPrice: number | null; currencyCode: string | null; billing: string | null };

export const priceOf = ({ netPrice, currencyCode, billing }: Price) =>
	`${money(netPrice ?? 0, currencyCode ?? "")}${PERIODS[billing ?? ""] ?? ""}`;

/** Until when it is paid for after a renewal, counted from the old day as in delivery_app.service_renew. */
export const renewedUntil = (renewsOn: string, billing: string | null) =>
	addMonths(renewsOn, billing === "monthly" ? 1 : 12);

export type ServiceValues = Record<
	"kind" | "name" | "domainName" | "netPrice" | "currencyCode" | "billing" | "renewsOn",
	string
>;

export type NewServiceValues = ServiceValues & Record<"chargeFirstPeriod", string>;

export const isDomain = ({ kind }: Pick<ServiceValues, "kind">) => kind === "domain";
export const isRenewable = ({ billing }: Pick<ServiceValues, "billing">) => billing !== "one_time";

/** Without what was typed before another kind or billing was chosen. */
export const toServiceRequest = (values: ServiceValues) => ({
	...values,
	netPrice: toAmount(values.netPrice),
	domainName: (isDomain(values) && values.domainName) || null,
	renewsOn: (isRenewable(values) && values.renewsOn) || null,
});

export const toNewServiceRequest = ({ chargeFirstPeriod, ...values }: NewServiceValues) => ({
	...toServiceRequest(values),
	chargeFirstPeriod: chargeFirstPeriod === "yes",
});
