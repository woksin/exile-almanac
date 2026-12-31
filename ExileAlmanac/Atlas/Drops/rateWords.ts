const perHundred = 'of 100 maps';

/** Says in plain words how many of 100 maps may give an item, from the low and high end of its range. */
export const inWords = (low: number, high: number) => {
    const from = Math.round(low);
    const to = Math.round(high);
    if (to < 1) return 'fewer than 1 of 100 maps';
    if (from < 1) return `at most ${to} ${perHundred}`;
    if (to >= 100) return `at least ${from} ${perHundred}`;
    return from === to ? `about ${from} ${perHundred}` : `between ${from} and ${to} ${perHundred}`;
};
