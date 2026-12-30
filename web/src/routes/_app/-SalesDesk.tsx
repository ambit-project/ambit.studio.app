import { useQuery } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { useRef, useState } from "react";
import { salesPeopleQuery } from "#/api/peopleQueries";
import { ACTION_KINDS, ALL_KINDS } from "#/components/data/actionKinds";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { CompanyBar } from "#/features/actions/CompanyBar";
import { CompanyPicker } from "#/features/actions/CompanyPicker";
import { useActionLog } from "#/features/actions/useActionLog";
import { DueActivities } from "#/features/activities/lists/DueActivities";
import { useActivityWindows } from "#/features/activities/windows/useActivityWindows";
import { useCan } from "#/features/auth/authQueries";
import type { HomeFilters } from "#/features/home/homeFilters";
import { LeadBoard } from "#/features/leads/board/LeadBoard";
import { useLeadSteps } from "#/features/leads/steps/useLeadSteps";

type Props = {
	filters: HomeFilters;
	/** Changes only what it gets. */
	onFilter: (change: HomeFilters) => void;
};

/** The whole day of a sales person on one page: with whom to work, the leads, and what is planned. */
export function SalesDesk({ filters, onFilter }: Props) {
	const { company, owner, tasks } = filters;
	const navigate = useNavigate();
	const seesAll = useCan("leads.all");
	const owners = useQuery({ ...salesPeopleQuery, enabled: seesAll }).data ?? [];
	const steps = useLeadSteps();
	const windows = useActivityWindows();
	const actions = useActionLog(({ companyId, lead }) =>
		windows.planFor(lead ? { leadId: lead.id } : { companyId }),
	);
	const picker = useRef<HTMLDivElement>(null);
	const [chosenHere, setChosenHere] = useState(false);
	return (
		<>
			<div ref={picker}>
				<CompanyPicker
					chosen={company}
					onChoose={(next) => {
						setChosenHere(true);
						onFilter({ company: next });
					}}
				/>
			</div>
			{company && (
				<CompanyBar
					key={company}
					companyId={company}
					focus={chosenHere}
					onLog={actions.log}
					onClose={() => {
						picker.current?.querySelector("input")?.focus();
						onFilter({ company: undefined });
					}}
				/>
			)}
			{actions.message}
			{steps.message}
			{/* Next to each other only where a column of the board still has room for a card. */}
			<div className="grid items-start gap-4 min-[1440px]:grid-cols-[1fr_23rem]">
				<div className="grid min-w-0 gap-3">
					{seesAll && (
						<FilterSelect
							label="Owner"
							value={owner}
							options={owners}
							onChange={(next) => onFilter({ owner: next })}
						/>
					)}
					<LeadBoard
						filters={{ company, owner }}
						steps={steps}
						moreActions={({ id, title, companyId, companyName }) =>
							ALL_KINDS.map((kind) => ({
								name: `Log ${ACTION_KINDS[kind].one}`,
								icon: ACTION_KINDS[kind].icon,
								onChoose: () => actions.log(kind, { companyId, companyName, lead: { id, title } }),
							}))
						}
						onShowAll={(stage) =>
							navigate({ to: "/leads", search: { view: "list", stage, owner } })
						}
					/>
				</div>
				<div className="min-w-0 max-md:order-first">
					<DueActivities
						week={tasks === "week"}
						onWeek={(week) => onFilter({ tasks: week ? "week" : undefined })}
					/>
				</div>
			</div>
			{steps.windows}
			{windows.element}
			{actions.window}
		</>
	);
}
