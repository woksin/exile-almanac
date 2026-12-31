import { formatAmount, formatWhole, plural } from '../Ui/format';
import type { LinkedGem } from './BuildSheet';
import type { BuildChanges, ItemChange, LineChange, SkillChange, StatChange } from './Comparing/BuildChanges';
import { ChangeKind } from './Comparing/ChangeKind';
import type { BuildStep } from './Comparing/Comparing';
import { formatSigned, isMainStat, mainStatsFirst, statLabel } from './pobStats';
import { PassiveNames } from './PassiveNames';

export const describeGem = (gem: LinkedGem) =>
    [gem.name, gem.level > 0 && `level ${gem.level}`, gem.quality > 0 && `${gem.quality}% quality`, !gem.enabled && 'switched off'].filter(Boolean).join(', ');

const WholeSkill = ({ change }: { change: SkillChange }) => {
    const added = change.kind === ChangeKind.added;
    const gems = added ? change.added : change.removed;
    const main = gems.find(gem => !gem.support) ?? gems[0];
    const links = gems.filter(gem => gem !== main);
    const title = <><strong className={added ? 'good' : 'bad'}>{added ? 'Added' : 'Removed'}</strong> {main ? describeGem(main) : change.skill}{added && !change.enabledAfter && ' (switched off)'}</>;
    return (
        <li>{links.length === 0 ? title : (
            <details>
                <summary>{title}</summary>
                <ul>{links.map((gem, index) => <li key={index}>{describeGem(gem)}</li>)}</ul>
            </details>
        )}</li>
    );
};

const Skill = ({ change }: { change: SkillChange }) => {
    if (change.kind !== ChangeKind.changed) return <WholeSkill change={change} />;
    return (
        <li><strong>{change.skill}</strong>
            <ul style={{ paddingLeft: '1rem' }}>
                {change.enabledBefore !== change.enabledAfter && <li>Switched {change.enabledAfter ? 'on' : 'off'}</li>}
                {change.added.map((gem, index) => <li key={`a${index}`}><span className='good'>Linked</span> {describeGem(gem)}</li>)}
                {change.removed.map((gem, index) => <li key={`r${index}`}><span className='bad'>Unlinked</span> {describeGem(gem)}</li>)}
                {change.changed.map((gem, index) => <li key={`c${index}`}>{describeGem(gem.before)} → {describeGem(gem.after)}</li>)}
            </ul>
        </li>
    );
};

const Line = ({ line }: { line: LineChange }) => {
    if (!line.before) return <li><span className='good'>New</span> {line.after}</li>;
    if (!line.after) return <li><span className='bad'>Gone</span> {line.before}</li>;
    return <li>{line.before} → {line.after}{typeof line.difference === 'number' && <strong> ({formatSigned(line.difference)})</strong>}</li>;
};

const Item = ({ change: { slot, before, after, lines, sameItem, highlights } }: { change: ItemChange }) => {
    const showBases = !sameItem && before?.name === after?.name;
    const name = (item?: ItemChange['before']) => item ? `${item.name}${showBases && item.base ? ` (${item.base})` : ''}` : 'empty';
    const stats = highlights.map(stat => `${formatSigned(stat.difference)}${stat.percent ? '%' : ''} ${stat.stat}`);
    const title = <><span className='quiet'>{slot}:</span> <strong>{sameItem ? name(after) : `${name(before)} → ${name(after)}`}</strong>{stats.length > 0 && `, ${stats.join(', ')}`}</>;
    const list = <ul style={{ paddingLeft: '1rem' }}>{lines.map((line, index) => <Line key={index} line={line} />)}</ul>;
    return (
        <li style={{ padding: '0.3rem 0' }}>
            {sameItem ? <>{title}{list}</> : lines.length === 0 ? title : <details><summary>{title}</summary>{list}</details>}
        </li>
    );
};

const written = (value?: number) => typeof value === 'number' ? formatAmount(value) : <span className='quiet'>not written</span>;

const StatTable = ({ stats }: { stats: StatChange[] }) => (
    <div className='table-scroll'><table className='ledger' style={{ width: 'auto' }}>
        <thead><tr><th scope='col'>Path of Building says</th><th scope='col' className='r'>Before</th><th scope='col' className='r'>After</th><th scope='col' className='r'>Difference</th></tr></thead>
        <tbody>{stats.map(stat => (
            <tr key={stat.name}><td>{statLabel(stat.name)}</td><td className='r'>{written(stat.before)}</td><td className='r'>{written(stat.after)}</td>
                <td className='r'>{typeof stat.before === 'number' && typeof stat.after === 'number' && formatSigned(stat.after - stat.before)}</td></tr>
        ))}</tbody>
    </table></div>
);

const Passives = ({ changes }: { changes: BuildChanges }) => {
    const moves = [
        { text: 'added', ids: changes.passivesAdded }, { text: 'removed', ids: changes.passivesRemoved }, { text: 'now for another weapon set', ids: changes.passivesMoved }
    ].filter(move => move.ids.length > 0);
    if (moves.length === 0) return null;
    return (
        <>
            <h4>Passives</h4>
            <p>{moves.map(move => `${formatWhole(move.ids.length)} ${move.text}`).join(', ')}.</p>
            {changes.otherTree && <p className='quiet'>The two versions use different versions of the passive tree, so some of this may be the game’s change and not yours.</p>}
            {moves.map(move => <p key={move.text}><strong>{move.text[0].toUpperCase() + move.text.slice(1)}:</strong> <PassiveNames ids={move.ids} added={move.text === 'added'} /></p>)}
        </>
    );
};

/** What changed since the version before, in the order a player would tell it. */
export const Changes = ({ step, changes }: { step: BuildStep; changes: BuildChanges }) => {
    const facts = [
        changes.levelBefore !== step.level && `Level ${changes.levelBefore} → ${step.level}`,
        changes.classBefore !== step.class && `Class ${changes.classBefore} → ${step.class}`,
        changes.ascendancyBefore !== step.ascendancy && `Ascendancy ${changes.ascendancyBefore || 'none'} → ${step.ascendancy || 'none'}`,
        changes.notesChanged && 'The notes in Path of Building changed'
    ].filter((fact): fact is string => !!fact);
    const passives = changes.passivesAdded.length + changes.passivesRemoved.length + changes.passivesMoved.length;
    const main = mainStatsFirst(changes.stats.filter(stat => isMainStat(stat.name)));
    const other = mainStatsFirst(changes.stats.filter(stat => !isMainStat(stat.name)));
    if (facts.length + changes.skills.length + changes.items.length + passives + changes.stats.length === 0) {
        return <p className='quiet'>Nothing the almanac compares has changed. It does not read the settings on Path of Building’s Configuration tab.</p>;
    }
    return (
        <>
            {changes.mostlyDifferent && <p><strong>This is mostly a different build.</strong></p>}
            {facts.length > 0 && <p>{facts.join('. ')}.</p>}
            {changes.skills.length > 0 && <><h4>Gems</h4><ul className='facts'>{changes.skills.map((change, index) => <Skill key={index} change={change} />)}</ul></>}
            {changes.items.length > 0 && <><h4>Items</h4><ul>{changes.items.map(change => <Item key={change.slot} change={change} />)}</ul></>}
            <Passives changes={changes} />
            {changes.stats.length > 0 && (
                <>
                    <h4>Numbers that moved</h4>
                    {changes.mainSkillBefore !== step.mainSkill && <p>Path of Building worked out damage for {changes.mainSkillBefore || 'no skill'} before and for {step.mainSkill || 'no skill'} now, so do not compare the damage numbers.</p>}
                    {main.length > 0 && <StatTable stats={main} />}
                    {other.length > 0 && <details><summary>{plural(other.length, 'other number')}</summary><StatTable stats={other} /></details>}
                    <p className='quiet'>These are Path of Building’s numbers, not the almanac’s. They also depend on the settings on its Configuration tab.</p>
                </>
            )}
        </>
    );
};
