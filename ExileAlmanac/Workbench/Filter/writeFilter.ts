import type { PriceLine } from '../../Market/Prices/Listing/Listing';
import names from './droppable.json';

export interface Tier { id: string; name: string; from: number; text: string; background: string; border: string; size: number; sound?: string; beam?: string; icon?: string }

export const startTiers: Tier[] = [
    { id: 'jackpot', name: 'Stop everything', from: 1, text: '20 16 8', background: '255 214 120 255', border: '255 255 255 255', size: 45, sound: '6 300', beam: 'Yellow', icon: '0 Yellow Star' },
    { id: 'good', name: 'Always pick up', from: 0.1, text: '255 214 120', background: '58 38 12 250', border: '255 214 120 255', size: 42, sound: '2 250', beam: 'Orange', icon: '1 Orange Diamond' },
    { id: 'fair', name: 'Worth a click', from: 0.01, text: '240 226 200', background: '36 44 52 245', border: '142 164 182 255', size: 38, icon: '2 White Circle' },
    { id: 'low', name: 'On the way', from: 0, text: '170 180 188', background: '20 27 33 220', border: '70 88 104 255', size: 32 }
];

/** Rounds to one digit, so a threshold reads like something a person chose: 318.5 becomes 300. */
export const roundThreshold = (value: number) => value > 0 ? Number(value.toPrecision(1)) : 0;

const droppable = new Set<string>(names);

/** Prices the filter can use. A name the game does not know makes it reject the whole filter, so anything else is left out. */
export const filterable = (prices: PriceLine[]) => prices.filter(line => droppable.has(line.name));

/** Sorts prices into tiers; tiers run from the highest threshold to the lowest. */
export const sortIntoTiers = (prices: PriceLine[], tiers: Tier[]) => {
    const ordered = [...tiers].sort((one, other) => other.from - one.from);
    const groups = new Map<string, PriceLine[]>(ordered.map(tier => [tier.id, []]));
    filterable(prices).forEach(line => {
        const tier = ordered.find(candidate => line.divine >= candidate.from);
        if (tier) groups.get(tier.id)!.push(line);
    });
    return ordered.map(tier => ({ tier, lines: groups.get(tier.id)!.sort((one, other) => other.divine - one.divine) }));
};

export const writeFilter = (prices: PriceLine[], tiers: Tier[], league: string, at: Date) => {
    const blocks = sortIntoTiers(prices, tiers).filter(group => group.lines.length > 0).map(({ tier, lines }) => [
        `# ${tier.name}`,
        'Show',
        `    BaseType == ${[...new Set(lines.map(line => `"${line.name}"`))].join(' ')}`,
        `    SetFontSize ${tier.size}`,
        `    SetTextColor ${tier.text}`,
        `    SetBackgroundColor ${tier.background}`,
        `    SetBorderColor ${tier.border}`,
        ...(tier.sound ? [`    PlayAlertSound ${tier.sound}`] : []),
        ...(tier.beam ? [`    PlayEffect ${tier.beam}`] : []),
        ...(tier.icon ? [`    MinimapIcon ${tier.icon}`] : [])
    ].join('\n'));
    return [`# Exile Almanac: currency by price, ${league}, ${at.toISOString().slice(0, 16).replace('T', ' ')} UTC`, ...blocks, ''].join('\n\n');
};
