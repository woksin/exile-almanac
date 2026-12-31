import type { DeathStory } from './Stories/Stories';

export interface Cause { name: string; deaths: number; latest: Date; areas: string[]; lessons: string[] }

/** The player's own causes, most frequent first. Capital letters do not make a new cause. Expects the newest death first. */
export const groupCauses = (deaths: DeathStory[]): Cause[] => {
    const causes = new Map<string, Cause>();
    deaths.filter(death => death.cause).forEach(death => {
        const key = death.cause.toLowerCase();
        const cause = causes.get(key) ?? { name: death.cause, deaths: 0, latest: death.at, areas: [], lessons: [] };
        cause.deaths++;
        if (!cause.areas.includes(death.areaName)) cause.areas.push(death.areaName);
        if (death.lesson && !cause.lessons.includes(death.lesson)) cause.lessons.push(death.lesson);
        causes.set(key, cause);
    });
    return [...causes.values()].sort((one, other) => other.deaths - one.deaths);
};
