import { plural } from '../../Ui/format';
import { RateDifference } from '../../Journal/Deaths/Patterns/RateDifference';
import type { ModifierToll } from './Toll/Toll';

/** The plain counts, which come before anything worked out from them. */
export const deathCounts = (toll: ModifierToll) =>
    `${plural(toll.deathsWith, 'death')} in ${plural(toll.runsWith, 'map')}, ${toll.deathsWithout} in ${toll.runsWithout} without`;

/** How sure the difference in deaths is. */
export const certainty = (toll: ModifierToll) => {
    if (toll.difference === RateDifference.moreOften) return 'More of these maps had a death than chance alone would often give';
    if (toll.difference === RateDifference.lessOften) return 'Fewer of these maps had a death than chance alone would often give';
    return toll.enough ? 'Not clear: chance alone could explain the difference' : `Too few maps to compare, ${toll.runsNeeded} needed with it and without it`;
};

export const timeWords = (toll: ModifierToll) => {
    if (typeof toll.timePercent !== 'number') return `Too few to say (${toll.timedRuns} of ${toll.timedRunsNeeded})`;
    const change = toll.timePercent - 100;
    return `${change === 0 ? 'The same' : `${Math.abs(change)}% ${change > 0 ? 'longer' : 'shorter'}`}, from ${plural(toll.timedRuns, 'map')}`;
};
