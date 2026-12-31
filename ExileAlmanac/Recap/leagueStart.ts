const startKey = 'almanac.league-start';

/** The day the player says their league began, as yyyy-mm-dd, or empty. The game log does not say. */
export const readLeagueStart = () => localStorage.getItem(startKey) ?? '';

export const keepLeagueStart = (day: string) => localStorage.setItem(startKey, day);

/** Unix seconds when a day began on this machine's clock, or 0 for no day. */
export const daySeconds = (day: string) => {
    const at = new Date(`${day}T00:00`).getTime();
    return Number.isFinite(at) ? Math.max(0, at / 1000) : 0;
};
