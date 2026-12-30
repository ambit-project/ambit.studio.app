import {
	infiniteQueryOptions,
	keepPreviousData,
	queryOptions,
	useMutation,
	useQueryClient,
} from "@tanstack/react-query";
import {
	crmActivitiesGet,
	crmActivitiesList,
	crmActivityComplete,
	crmActivityCreate,
	crmActivityDelete,
	crmActivityUpdate,
	crmCalendar,
	crmLeadsList,
} from "#/api/generated/crm/endpoints";
import type {
	CrmActivitiesRow,
	CrmActivityCreateRequest,
	CrmActivityUpdateRequest,
} from "#/api/generated/crm/models";
import { ACTIONS, ACTIVITIES, LEADS } from "#/api/queryKeys";
import type { ActionKind } from "#/components/data/actionKinds";
import { addDays } from "#/components/moments/days";
import { OPEN_STAGES } from "#/features/activities/openStages";

/** What each list of activities shows. */
export type Activity = Pick<
	CrmActivitiesRow,
	| "id"
	| "kind"
	| "title"
	| "assigneeName"
	| "companyId"
	| "companyName"
	| "leadId"
	| "startsAt"
	| "endsAt"
	| "doneAt"
>;

type Period = { first: string; last: string; person: string | undefined };

export const calendarQuery = ({ first, last, person }: Period) =>
	queryOptions({
		queryKey: [...ACTIVITIES, "calendar", first, last, person],
		queryFn: async ({ signal }) => {
			// The database counts days in Poland. Somebody elsewhere needs a bit of the days around.
			const { items } = await crmCalendar(
				{ from: addDays(first, -1), to: addDays(last, 1), userId: person },
				{ signal },
			);
			// A function of the database cannot promise that a column is never empty. These come from the same table.
			return items as Activity[];
		},
		placeholderData: keepPreviousData,
	});

/** Not done in time, the oldest first. */
export const overdueQuery = (person: string | undefined) =>
	queryOptions({
		queryKey: [...ACTIVITIES, "overdue", person],
		queryFn: ({ signal }) =>
			crmActivitiesList(
				{
					isOpen: true,
					startsAtTo: new Date().toISOString(),
					assigneeId: person,
					sort: "startsAt",
					pageSize: 200,
				},
				{ signal },
			),
		placeholderData: keepPreviousData,
	});

/** What a person should do today, or also in the next six days. What is overdue is always here, at the top. */
export const dueQuery = (person: string, week: boolean) =>
	infiniteQueryOptions({
		queryKey: [...ACTIVITIES, "due", person, week],
		queryFn: ({ pageParam, signal }) => {
			const midnight = new Date();
			midnight.setHours(24, 0, 0, 0);
			if (week) {
				midnight.setDate(midnight.getDate() + 6);
			}
			return crmActivitiesList(
				{
					isOpen: true,
					startsAtTo: midnight.toISOString(),
					assigneeId: person,
					sort: "startsAt",
					pageSize: 8,
					page: pageParam,
				},
				{ signal },
			);
		},
		initialPageParam: 1,
		getNextPageParam: ({ hasMore }, _, page) => (hasMore ? page + 1 : undefined),
		placeholderData: keepPreviousData,
	});

export type About = { leadId: string } | { companyId: string };

export const activitiesAboutQuery = (about: About) =>
	queryOptions({
		queryKey: [...ACTIVITIES, "about", about],
		queryFn: ({ signal }) =>
			crmActivitiesList({ ...about, sort: "startsAt", desc: true, pageSize: 200 }, { signal }),
	});

export const activityQuery = (id: string) =>
	queryOptions({
		queryKey: [...ACTIVITIES, "one", id],
		queryFn: ({ signal }) => crmActivitiesGet(id, { signal }),
		// Somebody is about to change it.
		staleTime: 0,
	});

export type FoundLead = { id: string; title: string; companyName: string };

/** Open leads by the name of their company. */
export const leadChoiceQuery = (text: string) => ({
	queryKey: [...LEADS, "search", text],
	queryFn: async (): Promise<FoundLead[]> =>
		(
			await crmLeadsList({
				q: text || undefined,
				stageIn: OPEN_STAGES,
				sort: "createdAt",
				desc: true,
				pageSize: 20,
			})
		).items,
});

export function useReadActivity() {
	const queryClient = useQueryClient();
	return (id: string) => queryClient.query(activityQuery(id));
}

/** Also after a refusal: it often means that the page is out of date. */
function useRefresh() {
	const queryClient = useQueryClient();
	return () =>
		Promise.all([
			queryClient.invalidateQueries({ queryKey: ACTIVITIES }),
			// The next step of a lead is its first open activity.
			queryClient.invalidateQueries({ queryKey: LEADS }),
			// A completed call or meeting is also something done.
			queryClient.invalidateQueries({ queryKey: ACTIONS }),
		]);
}

export function useCreateActivity() {
	return useMutation({
		mutationFn: (data: CrmActivityCreateRequest) => crmActivityCreate(data),
		onSuccess: useRefresh(),
	});
}

export function useChangeActivity() {
	return useMutation({
		mutationFn: (data: CrmActivityUpdateRequest) => crmActivityUpdate(data),
		onSuccess: useRefresh(),
	});
}

type Version = Pick<CrmActivitiesRow, "id" | "rowVersion" | "title">;

type How = { action?: ActionKind | null; comment?: string | null };

/** A call and a meeting say by themselves what was done. A follow-up with a company does not. */
export const asksHow = ({ kind, companyId }: Pick<CrmActivitiesRow, "kind" | "companyId">) =>
	kind === "follow_up" && companyId !== null;

export function useCompleteActivity() {
	return useMutation({
		mutationFn: ({ id, rowVersion, action, comment }: Version & How) =>
			crmActivityComplete({ id, rowVersion, action, comment }),
		onSettled: useRefresh(),
	});
}

export function useDeleteActivity() {
	const queryClient = useQueryClient();
	const refresh = useRefresh();
	return useMutation({
		mutationFn: ({ id, rowVersion }: Version) => crmActivityDelete({ id, rowVersion }),
		onSuccess: (_, { id }) => queryClient.removeQueries({ queryKey: activityQuery(id).queryKey }),
		onSettled: refresh,
	});
}
