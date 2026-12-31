import { queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	jobsFailedTasksList,
	jobsTaskKindsList,
	jobsTaskRetry,
} from "#/api/generated/jobs/endpoints";
import { LEADS } from "#/api/queryKeys";

const JOBS = ["jobs"] as const;

/** The worker changes them all the time, also while somebody looks. */
const REFRESH = 5000;

export const taskKindsQuery = queryOptions({
	queryKey: [...JOBS, "kinds"],
	queryFn: async ({ signal }) =>
		(await jobsTaskKindsList({ sort: "name", pageSize: 200 }, { signal })).items,
	refetchInterval: REFRESH,
});

/** Only the newest. Older ones come when these are done. */
export const failedTasksQuery = queryOptions({
	queryKey: [...JOBS, "failed"],
	queryFn: ({ signal }) =>
		jobsFailedTasksList({ sort: "failedAt", desc: true, pageSize: 50 }, { signal }),
	refetchInterval: REFRESH,
});

export function useRetryTask() {
	const queryClient = useQueryClient();
	return useMutation({
		mutationFn: (id: string | null) => jobsTaskRetry({ id }),
		// Also after a refusal: it often means that the list is out of date.
		onSettled: () =>
			Promise.all([
				queryClient.invalidateQueries({ queryKey: JOBS }),
				// An offer whose mail is tried again is being sent.
				queryClient.invalidateQueries({ queryKey: LEADS }),
			]),
	});
}
