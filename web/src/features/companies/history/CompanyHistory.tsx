import { useQuery } from "@tanstack/react-query";
import type { CrmCompaniesRow } from "#/api/generated/crm/models";
import { namesQuery } from "#/api/peopleQueries";
import { day } from "#/components/data/dates";
import { HistoryDialog } from "#/components/history/HistoryDialog";
import { companyChangesQuery } from "#/features/companies/companyQueries";
import { useDictionaries } from "#/features/companies/dictionaryQueries";
import { COMPANY_COLUMNS } from "#/features/companies/history/companyColumns";

export function CompanyHistory({ company: { id, name } }: { company: CrmCompaniesRow }) {
	const { countries, industries, sizes } = useDictionaries();
	const names = useQuery(namesQuery).data;
	const entries: Record<string, { code: string; name: string }[]> = {
		country_code: countries,
		industry_code: industries,
		size_code: sizes,
	};
	return (
		<HistoryDialog
			name={name}
			query={companyChangesQuery(id)}
			columns={COMPANY_COLUMNS}
			show={(column, value) => {
				const text = String(value);
				switch (column) {
					case "client_since":
						return day(text);
					case "responsible_id":
						return names?.get(text) ?? "Unknown";
					default:
						return entries[column]?.find(({ code }) => code === text)?.name ?? text;
				}
			}}
		/>
	);
}
