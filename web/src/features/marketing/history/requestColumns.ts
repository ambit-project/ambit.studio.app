/** The followed columns of marketing.requests, as on the page of a request. */
export const REQUEST_COLUMNS = {
	title: "Title",
	kind: "Kind",
	channel: "Channel",
	due_on: "Due",
	description: "What is needed",
	status: "Status",
	ordered_by: "Ordered by",
	assignee_id: "Assigned to",
	result: "Result",
	closed_at: "Closed",
};

/** The followed columns of marketing.request_files. */
export const FILE_COLUMNS = {
	name: "File",
	content_type: "Type",
	size: "Size",
	request_id: "Request",
};

/** The followed columns of marketing.request_links. */
export const LINK_COLUMNS = { label: "Link", address: "Address", request_id: "Request" };
