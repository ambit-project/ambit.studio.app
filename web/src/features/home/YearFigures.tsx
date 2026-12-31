import { useQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { closedLeadsQuery, companiesCountQuery } from "#/features/home/figuresQueries";
import { Tile, Tiles } from "#/features/home/Tile";

/** How sales go this year. */
export function YearFigures() {
	const year = new Date().getFullYear();
	const companies = useQuery(companiesCountQuery);
	const closed = useQuery(closedLeadsQuery(year));
	return (
		<DataState query={closed}>
			{({ won, lost }) => (
				<Tiles label="Sales figures">
					<Tile name={`Won in ${year}`} value={won} to="/sales-report" />
					<Tile
						name={`Lost in ${year}`}
						value={lost}
						to="/leads"
						search={{ view: "list", stage: "lost" }}
					/>
					<Tile name="Conversion rate" value={rate(won, lost)} to="/sales-report" />
					<Tile
						name="Companies"
						value={companies.data?.toLocaleString("en-GB") ?? "–"}
						to="/companies"
					/>
				</Tiles>
			)}
		</DataState>
	);
}

/** Of closed leads. An open one can still go either way. */
const rate = (won: number, lost: number) =>
	won + lost > 0 ? `${Math.round((won / (won + lost)) * 100)}%` : "–";
