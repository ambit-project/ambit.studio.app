import { expect, test } from "vitest";
import {
	renewedUntil,
	toNewServiceRequest,
	toServiceRequest,
} from "#/features/projects/services/services";

const TYPED = {
	kind: "domain",
	name: "Address of the shop",
	domainName: "example.com",
	netPrice: "1 200,50",
	currencyCode: "PLN",
	billing: "yearly",
	renewsOn: "2027-05-01",
};

test("a domain is sent whole", () => {
	expect(toServiceRequest(TYPED)).toEqual({ ...TYPED, netPrice: 1200.5 });
});

test("what a field held before it disappeared is not sent", () => {
	expect(toServiceRequest({ ...TYPED, kind: "software", billing: "one_time" })).toMatchObject({
		domainName: null,
		renewsOn: null,
	});
	expect(toServiceRequest({ ...TYPED, renewsOn: "" }).renewsOn).toBeNull();
});

test("the first period is charged unless it was paid for elsewhere", () => {
	expect(toNewServiceRequest({ ...TYPED, chargeFirstPeriod: "yes" }).chargeFirstPeriod).toBe(true);
	expect(toNewServiceRequest({ ...TYPED, chargeFirstPeriod: "no" }).chargeFirstPeriod).toBe(false);
});

test.each([
	["2027-05-01", "yearly", "2028-05-01"],
	["2028-02-29", "yearly", "2029-02-28"],
	["2027-01-31", "monthly", "2027-02-28"],
	["2026-12-15", "monthly", "2027-01-15"],
])("the same days as in the tests of the database: %s, %s", (from, billing, to) => {
	expect(renewedUntil(from, billing)).toBe(to);
});
