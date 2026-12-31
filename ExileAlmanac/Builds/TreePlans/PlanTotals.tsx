import { useMemo, useState } from 'react';
import type { TreeNode } from '../Growing/tree';
import { addUp, groupNames, type StatTotal } from './totals';

const Lines = ({ title, totals, empty }: { title: string; totals: StatTotal[]; empty: string }) => (
    <div style={{ minWidth: 0, overflowWrap: 'anywhere' }}>
        <h3>{title}</h3>
        {totals.length === 0 && <p className='quiet'>{empty}</p>}
        {groupNames.map(name => ({ name, lines: totals.filter(total => total.group === name) })).filter(group => group.lines.length > 0).map(group => (
            <div key={group.name}><h4>{group.name}</h4><ul className='plain-list'>{group.lines.map(line => <li key={line.text}>{line.text}{line.times > 1 && ` (${line.times} times)`}</li>)}</ul></div>
        ))}
    </div>
);

/** What the stat lines of the planned and the dropped passives add up to. */
export const PlanTotals = ({ added, dropped }: { added: TreeNode[]; dropped: TreeNode[] }) => {
    const [text, setText] = useState('');
    const [gained, lost] = useMemo(() => [added, dropped].map(nodes => addUp(nodes.flatMap(node => node.stats))), [added, dropped]);
    const holds = (total: StatTotal) => text.toLowerCase().split(/\s+/).every(word => total.text.toLowerCase().includes(word));
    const empty = text.trim() ? 'No line matches.' : 'Nothing.';
    return (
        <>
            <div className='bar'><div className='field'><label htmlFor='plan-stats'>Search these stats</label><input id='plan-stats' className='plain' type='search' value={text} onChange={event => setText(event.target.value)} /></div></div>
            <div className='columns'>
                <Lines title='Planned passives give' totals={gained.filter(holds)} empty={empty} />
                {dropped.length > 0 && <Lines title='Dropped passives take away' totals={lost.filter(holds)} empty={empty} />}
            </div>
            <p className='quiet'>Equal lines are added up. Lines with a condition number, and those that say more or less, are listed as they are. Jewels and what the passives do to your damage are not worked out.</p>
        </>
    );
};
