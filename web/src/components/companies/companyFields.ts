import { choices, useDictionaries } from "#/api/dictionaryQueries";
import type { CrmCompaniesRow } from "#/api/generated/crm/models";
import type { FormField } from "#/components/forms/DialogForm";

export type CompanyName =
	| "name"
	| "countryCode"
	| "taxId"
	| "industryCode"
	| "sizeCode"
	| "phone"
	| "email"
	| "website"
	| "address";

export type CompanyValues = Record<CompanyName, string>;

export const EMPTY_COMPANY: CompanyValues = {
	name: "",
	countryCode: "PL",
	taxId: "",
	industryCode: "",
	sizeCode: "",
	phone: "",
	email: "",
	website: "",
	address: "",
};

/** For a new company and for a change, so they never differ. */
export function useCompanyFields(current: CompanyValues): FormField<CompanyName>[] {
	const { countries, industries, sizes } = useDictionaries();
	const none = "Not known";
	return [
		{ name: "name", label: "Name" },
		{ name: "countryCode", label: "Country", options: choices(countries, current.countryCode) },
		{ name: "taxId", label: "Tax number" },
		{
			name: "industryCode",
			label: "Industry",
			options: choices(industries, current.industryCode),
			none,
		},
		{ name: "sizeCode", label: "Employees", options: choices(sizes, current.sizeCode), none },
		{ name: "phone", label: "Phone", type: "tel" },
		{ name: "email", label: "Email", type: "email" },
		{ name: "website", label: "Website" },
		{ name: "address", label: "Address" },
	];
}

/** A choice of nothing is no code, and not an empty one. */
export const toCompanyRequest = ({ industryCode, sizeCode, ...values }: CompanyValues) => ({
	...values,
	industryCode: industryCode || null,
	sizeCode: sizeCode || null,
});

export const companyValues = (company: CrmCompaniesRow): CompanyValues => ({
	name: company.name,
	countryCode: company.countryCode,
	taxId: company.taxId ?? "",
	industryCode: company.industryCode ?? "",
	sizeCode: company.sizeCode ?? "",
	phone: company.phone ?? "",
	email: company.email ?? "",
	website: company.website ?? "",
	address: company.address ?? "",
});
