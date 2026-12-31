import { formatAmount } from '../Ui/format';

// Labels as Path of Building shows them (BuildDisplayStats.lua, MIT licence), in the order worth reading first.
const labels: Record<string, string> = {
    FullDPS: 'Full DPS', CombinedDPS: 'Combined DPS', TotalDPS: 'Hit DPS', TotalDotDPS: 'Total DoT DPS', AverageDamage: 'Average damage', Speed: 'Attack or cast rate',
    CritChance: 'Effective crit chance', CritMultiplier: 'Crit multiplier', HitChance: 'Hit chance', ManaCost: 'Mana cost',
    TotalEHP: 'Effective hit pool', Life: 'Life', EnergyShield: 'Energy shield', Mana: 'Mana', Spirit: 'Spirit', SpiritUnreserved: 'Unreserved spirit', Armour: 'Armour', Evasion: 'Evasion',
    FireResist: 'Fire resistance', ColdResist: 'Cold resistance', LightningResist: 'Lightning resistance', ChaosResist: 'Chaos resistance',
    PhysicalMaximumHitTaken: 'Physical max hit', FireMaximumHitTaken: 'Fire max hit', ColdMaximumHitTaken: 'Cold max hit', LightningMaximumHitTaken: 'Lightning max hit', ChaosMaximumHitTaken: 'Chaos max hit',
    LifeRegenRecovery: 'Life regeneration', ManaRegenRecovery: 'Mana regeneration', EffectiveMovementSpeedMod: 'Movement speed modifier', Str: 'Strength', Dex: 'Dexterity', Int: 'Intelligence'
};
const order = Object.keys(labels);

export const isMainStat = (name: string) => name in labels;

/** The label, or for a number the almanac does not know, the program's own name with spaces in it. */
export const statLabel = (name: string) => labels[name] ?? name.replace(/([a-z])([A-Z])/g, '$1 $2');

export const mainStatsFirst = <T extends { name: string }>(stats: T[]) => {
    const rank = (stat: T) => isMainStat(stat.name) ? order.indexOf(stat.name) : order.length;
    return [...stats].sort((one, other) => rank(one) - rank(other) || one.name.localeCompare(other.name));
};

export const formatSigned = (value: number) => `${value > 0 ? '+' : value < 0 ? '−' : ''}${formatAmount(Math.abs(value))}`;
