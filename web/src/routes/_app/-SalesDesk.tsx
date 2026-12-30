import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { salesPeopleQuery } from "#/api/peopleQueries";
import { ACTION_KINDS, ALL_KINDS } from "#/components/data/actionKinds";
import { Page } from "#/components/layout/Page";
import { Tabs } from "#/components/layout/Tabs";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { ActionList } from "#/features/actions/ActionList";
import { CompanyBar } from "#/features/actions/CompanyBar";
import { CompanyColumn } from "#/features/actions/CompanyColumn";
import type { DeskFilters } from "#/features/actions/deskFilters";
import { TodayCount } from "#/features/actions/TodayCount";
import { useActionLog } from "#/features/actions/useActionLog";
import { DueActivities } from "#/features/activities/lists/DueActivities";
import { useActivityWindows } from "#/features/activities/windows/useActivityWindows";
import { useCan } from "#/features/auth/authQueries";
import { CompanyContacts } from "#/features/contacts/CompanyContacts";
import { OpenLeads } from "#/features/leads/list/OpenLeads";
import { useLeadSteps } from "#/features/leads/steps/useLeadSteps";
import { CompanyNotes } from "#/features/notes/CompanyNotes";

type Props = {
	filters: DeskFilters;
	/** Changes only what it gets. */
	onFilter: (change: DeskFilters) => void;
};

/** The whole day of a sales person on one page: with whom to work, what about, and what is planned. */
export function SalesDesk({ filters, onFilter }: Props) {
	const { company, owner, tab = "leads", tasks } = filters;
	const seesAll = useCan("leads.all");
	const owners = useQuery({ ...salesPeopleQuery, enabled: seesAll }).data ?? [];
	const steps = useLeadSteps();
	const windows = useActivityWindows();
	const actions = useActionLog(({ companyId, lead }) =>
		windows.planFor(lead ? { leadId: lead.id } : { companyId }),
	);
	const [chosenHere, setChosenHere] = useState(false);
	const tabs = [
		{
			name: "Leads",
			value: "leads" as const,
			content: (
				<OpenLeads
					companyId={company}
					owner={owner}
					filter={
						seesAll && (
							<FilterSelect
								label="Owner"
								value={owner}
								options={owners}
								onChange={(next) => onFilter({ owner: next })}
							/>
						)
					}
					steps={steps}
					moreActions={({ id, title, companyId, companyName }) =>
						ALL_KINDS.map((kind) => ({
							name: `Log ${ACTION_KINDS[kind].one}`,
							icon: ACTION_KINDS[kind].icon,
							onChoose: () => actions.log(kind, { companyId, companyName, lead: { id, title } }),
						}))
					}
				/>
			),
		},
		{
			name: "Actions",
			value: "actions" as const,
			content: <ActionList key={company} companyId={company} />,
		},
		...(company
			? [
					{
						name: "Contacts",
						value: "contacts" as const,
						content: <CompanyContacts key={company} companyId={company} narrow />,
					},
					{
						name: "Notes",
						value: "notes" as const,
						content: <CompanyNotes key={company} companyId={company} />,
					},
				]
			: []),
	];
	return (
		<Page title="Sales desk" beside={<TodayCount />}>
			{actions.message}
			{steps.message}
			<div className="grid grid-cols-1 items-start gap-4 lg:grid-cols-[13rem_minmax(0,1fr)] xl:grid-cols-[13rem_minmax(0,1fr)_18rem]">
				<CompanyColumn
					chosen={company}
					onChoose={(next) => {
						setChosenHere(true);
						// Contacts and notes go away with the company, so the next one does not open on them.
						const isOfCompany = tab === "contacts" || tab === "notes";
						onFilter({ company: next, ...(!next && isOfCompany && { tab: undefined }) });
					}}
				/>
				<div className="grid min-w-0 grid-cols-1 gap-4">
					{company && (
						<CompanyBar key={company} companyId={company} focus={chosenHere} onLog={actions.log} />
					)}
					<Tabs
						label={company ? "About the company" : "About all companies"}
						tabs={tabs}
						// An address can have a tab that only one company has.
						value={tabs.some(({ value }) => value === tab) ? tab : "leads"}
						onChange={(next) => onFilter({ tab: next === "leads" ? undefined : next })}
					/>
				</div>
				<div className="min-w-0 lg:max-xl:col-start-2">
					<DueActivities
						week={tasks === "week"}
						onWeek={(week) => onFilter({ tasks: week ? "week" : undefined })}
					/>
				</div>
			</div>
			{steps.windows}
			{windows.element}
			{actions.window}
		</Page>
	);
}
