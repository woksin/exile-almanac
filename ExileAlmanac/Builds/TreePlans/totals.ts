export interface StatTotal { group: string; text: string; times: number }

const groups: [name: string, words: RegExp][] = [
    ['Attributes', /\b(strength|dexterity|intelligence|attributes?)\b/i],
    ['Resistances', /\bresistances?\b/i],
    ['Life, mana and defences', /\b(life|mana|energy shield|armour|evasion|block|deflection|spirit|ward)\b/i],
    ['Minions and allies', /\b(minions?|allies|companions?|totems?)\b/i],
    ['Damage and critical hits', /\b(damage|critical|penetrates?)\b/i],
    ['Speed', /\bspeed\b/i]
];
const other = 'Everything else';
export const groupNames = [...groups.map(([name]) => name), other];

// A number after one of these words sets a condition, and "more" and "less" multiply: neither can be added up.
const condition = /\b(every|last|past|below|above|least|most|than|within|reach|per|to)\s*$/i;
const multiplies = /^%?\s+(more|less)\b/i;
const adds = /^%|^\s+to\b/;

/** The first number of a line, when it is safe to add to that of an equal line. */
const amountIn = (line: string) => {
    const found = /[+-]?\d+(?:\.\d+)?/.exec(line);
    if (!found) return undefined;
    const [before, after] = [line.slice(0, found.index), line.slice(found.index + found[0].length)];
    return condition.test(before) || multiplies.test(after) || !(found[0].startsWith('+') || adds.test(after)) || /^\s+to\s+\d/.test(after)
        ? undefined : { before, after, value: Number(found[0]), plus: found[0].startsWith('+') };
};

/** Stat lines added up where they are equal but for their first number. The others are counted when they come more than once. */
export const addUp = (lines: string[]): StatTotal[] => {
    const totals = new Map<string, { line: string; sum: number; times: number; amount: ReturnType<typeof amountIn> }>();
    for (const line of lines) {
        const amount = amountIn(line);
        const key = amount ? `${amount.before}#${amount.plus ? '+' : ''}${amount.after}` : line;
        const total = totals.get(key);
        if (total) { total.sum += amount?.value ?? 0; total.times++; }
        else totals.set(key, { line, sum: amount?.value ?? 0, times: 1, amount });
    }
    return [...totals.values()].map(({ line, sum, times, amount }) => ({
        group: groups.find(([, words]) => words.test(line))?.[0] ?? other,
        text: amount ? `${amount.before}${amount.plus && sum >= 0 ? '+' : ''}${Math.round(sum * 100) / 100}${amount.after}` : line,
        times: amount ? 1 : times
    })).sort((a, b) => a.text.replace(/^[\d.+-]+/, '').localeCompare(b.text.replace(/^[\d.+-]+/, '')));
};
