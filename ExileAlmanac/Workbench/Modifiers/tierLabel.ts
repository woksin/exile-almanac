import type { ItemAffix, ModifierAnswer } from './Modifiers';

export const tierLabel = (affix: ItemAffix, index: number) => {
    if (!affix.tier) return '';
    const ranges = affix.lines.find(line => line.index === index)?.rolls.map(roll => roll.range).filter(Boolean);
    return `Tier ${affix.tier}${affix.tierCount ? ` of ${affix.tierCount}` : ''}${ranges?.length ? `, ${ranges.join(' and ')}` : ''}`;
};

export const certainTier = (answer: ModifierAnswer | undefined, index: number) => {
    if (!answer) return '';
    const alternatives = answer.alternatives.length ? answer.alternatives.map(option => option.affixes) : [[]];
    const labels = alternatives.map(option => [...answer.common, ...option]
        .filter(affix => affix.lines.some(line => line.index === index))
        .map(affix => tierLabel(affix, index)).sort().join('; '));
    return labels.every(label => label === labels[0]) ? labels[0] : '';
};
