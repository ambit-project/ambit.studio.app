/** The top of an axis: a round number that is not much above the highest value. */
export function topOf(highest: number) {
	if (highest <= 0) {
		return 1;
	}
	const power = 10 ** Math.floor(Math.log10(highest));
	const step = [1, 1.5, 2, 3, 4, 5, 6, 8, 10].find((one) => one * power >= highest) ?? 10;
	return step * power;
}

const SHORT = new Intl.NumberFormat("en-GB", { notation: "compact", maximumFractionDigits: 1 });

export const short = (value: number) => SHORT.format(value);
