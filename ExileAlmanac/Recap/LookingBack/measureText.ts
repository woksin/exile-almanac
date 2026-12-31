import { formatWhole } from '../../Ui/format';
import { Difference } from './Comparing/Difference';
import type { MeasuredPlay } from './Comparing/Comparing';
import { PlayMeasure } from './PlayMeasure';

/** Shares and map times are ratios; deaths are counted by the hour. */
const isRate = (measure: PlayMeasure) => measure === PlayMeasure.deathsPerHour;

export const formatMeasure = (measure: PlayMeasure, value: number) => isRate(measure) ? `${value.toFixed(2)} an hour` : `${Math.round(value * 100)}%`;

export const formatRange = (measure: PlayMeasure, low: number, high: number) => {
    const [from, to] = [formatMeasure(measure, low), formatMeasure(measure, high)];
    if (from === to) return from;
    return isRate(measure) ? `${low.toFixed(2)} to ${to}` : `${from} to ${to}`;
};

const headlines: Record<PlayMeasure, [more: string, less: string]> = {
    [PlayMeasure.unknown]: ['', ''],
    [PlayMeasure.deathsPerHour]: ['More deaths per hour than usual', 'Fewer deaths per hour than usual'],
    [PlayMeasure.mapTime]: ['Longer in the same maps than usual', 'Shorter in the same maps than usual'],
    [PlayMeasure.townShare]: ['More time in town and hideout than usual', 'Less time in town and hideout than usual'],
    [PlayMeasure.lateDeaths]: ['More of your deaths came late in long sessions', 'Fewer of your deaths came late in long sessions']
};

export const headline = (one: MeasuredPlay) => headlines[one.measure][one.difference === Difference.more ? 0 : 1];

export const against = (one: MeasuredPlay) => {
    switch (one.difference) {
        case Difference.more: return 'more than usual';
        case Difference.less: return 'less than usual';
        case Difference.withinUsual: return 'within your usual range';
        default: return 'too little data';
    }
};

export const amount = (value: number, countedIn: string) => `${value > 0 && value < 1 ? 'under 1' : formatWhole(Math.round(value))} ${countedIn}`;
