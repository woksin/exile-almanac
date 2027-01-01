import type { ItemNumbers, WeaponDamage } from './Reading/ItemNumbers';

const amount = new Intl.NumberFormat('en-GB', { maximumFractionDigits: 2 });
const whole = new Intl.NumberFormat('en-GB', { maximumFractionDigits: 0 });

/** As exact as it can matter, for a number that is held against a limit. */
export const formatDamage = (value: number) => value > 0 && value < 0.005 ? 'less than 0.01' : amount.format(value);
/** For reading: nobody chooses a weapon by its decimals. */
const roundDamage = (value: number) => value < 10 ? formatDamage(value) : whole.format(value);

const damageParts = [
    ['physical', 'physical'], ['fire', 'fire'], ['cold', 'cold'], ['lightning', 'lightning'],
    ['otherElemental', 'elemental (type not copied)'], ['chaos', 'chaos'],
] as const;

const Numbers = ({ numbers }: { numbers: ItemNumbers }) => {
    const damage = numbers.damage;
    const kinds = damage && damageParts.filter(([key]) => damage[key] > 0)
        .map(([key, label]) => `${roundDamage(damage[key])} ${label}`).join(', ');
    const defences = [[numbers.armour, 'armour'], [numbers.evasion, 'evasion'], [numbers.energyShield, 'energy shield']] as const;
    const defenceText = defences.flatMap(([value, label]) => value == null ? [] : [`${amount.format(value)} ${label}`]).join(', ');
    return (
        <>
            {damage && <>
                <p><strong>{roundDamage(damage.total)} damage per second</strong>{damage.criticalChance != null && ` · ${amount.format(damage.criticalChance)}% critical hit chance`}</p>
                <p className='quiet'>{kinds}{damage.physicalAtTwentyQuality != null && `. At 20% quality about ${roundDamage(damage.physicalAtTwentyQuality)} physical`}.</p>
            </>}
            {defenceText && <p>{defenceText}.</p>}
        </>
    );
};

export const AboutNumbers = ({ damage = true, defences = true }: { damage?: boolean; defences?: boolean }) => (
    <details className='quiet'>
        <summary>How to read these numbers</summary>
        {damage && <p>Damage per second is the average damage per hit times attacks per second. It uses the copied weapon properties, including local modifiers and quality. It does not count critical hits, reloads, skills, passives or support gems.</p>}
        {defences && <p>Armour, evasion and energy shield are copied as shown. They are not added together.</p>}
    </details>
);

const hasDefences = (numbers?: ItemNumbers) => numbers?.armour != null || numbers?.evasion != null || numbers?.energyShield != null;

/** In a list, put one AboutNumbers under the list and leave `explained` out. */
export const ItemNumbersSummary = ({ numbers, explained = false }: { numbers?: ItemNumbers; explained?: boolean }) => numbers ? (
    <>
        <Numbers numbers={numbers} />
        {explained && <AboutNumbers damage={!!numbers.damage} defences={hasDefences(numbers)} />}
    </>
) : null;

/** The change in one phrase, or nothing when either of them has no damage or it stays the same. */
export const damageChange = (before?: ItemNumbers, after?: ItemNumbers) => {
    if (!before?.damage || !after?.damage) return undefined;
    const by = after.damage.total - before.damage.total;
    return Math.abs(by) < 1e-9 ? undefined : { more: by > 0, text: `${by > 0 ? '+' : '−'}${roundDamage(Math.abs(by))} damage per second` };
};

const DamageChange = ({ first, second }: { first: WeaponDamage; second: WeaponDamage }) => {
    const difference = second.total - first.total;
    const changed = damageParts.filter(([key]) => Math.abs(second[key] - first[key]) > 1e-9);
    if (Math.abs(difference) < 1e-9) return <p>Same damage per second.</p>;
    const only = changed.length === 1 && changed[0][0] !== 'otherElemental' ? changed[0][1] : undefined;
    return <p>{roundDamage(Math.abs(difference))} {difference > 0 ? 'more' : 'less'} damage per second{only ? `, all of it from ${only}` : ''}.</p>;
};

export const ItemNumbersComparison = ({ first, second, before, after }: { first: string; second: string; before?: ItemNumbers; after?: ItemNumbers }) => {
    if (!before && !after) return null;
    return (
        <>
            {before?.damage && after?.damage && <DamageChange first={before.damage} second={after.damage} />}
            {before && <div><p><strong>{first}</strong></p><Numbers numbers={before} /></div>}
            {after && <div><p><strong>{second}</strong></p><Numbers numbers={after} /></div>}
            <AboutNumbers damage={!!(before?.damage || after?.damage)} defences={hasDefences(before) || hasDefences(after)} />
        </>
    );
};
