import type { MapRun } from './Runs/Listing/Listing';

export interface MapStats { code: string; name: string; runs: number; median: number; deaths: number; yields: number; yieldDivine: number }

/** Each map with its runs: the middle time inside, deaths, and the average of the yields that were noted. */
export const statsPerMap = (runs: MapRun[]): MapStats[] => {
    const groups = new Map<string, MapRun[]>();
    runs.forEach(run => groups.set(run.areaCode, [...(groups.get(run.areaCode) ?? []), run]));
    return [...groups.values()].map(group => {
        const times = group.map(run => run.seconds).sort((one, other) => one - other);
        const noted = group.filter(run => run.hasYield);
        return {
            code: group[0].areaCode, name: group[0].areaName, runs: group.length, median: times[Math.floor(times.length / 2)],
            deaths: group.reduce((sum, run) => sum + run.deaths, 0), yields: noted.length,
            yieldDivine: noted.length > 0 ? noted.reduce((sum, run) => sum + run.yieldDivine, 0) / noted.length : 0
        };
    }).sort((one, other) => other.runs - one.runs || one.name.localeCompare(other.name));
};
