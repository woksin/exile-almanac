import { useDeferredValue, useMemo, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { formatWhole } from '../../Ui/format';
import { Kind, kindNames, type TreeNode } from '../Growing/tree';

export interface Reachable { node: TreeNode; points: number }

interface FindPassivesProps {
    reachable: Reachable[];
    wanted: ReadonlySet<number>;
    onWant: (id: number) => void;
    onShow: (node: TreeNode) => void;
}

const many = 25;

/** The notables near the plan with what each costs, to search by stat. */
export const FindPassives = ({ reachable, wanted, onWant, onShow }: FindPassivesProps) => {
    const [text, setText] = useState('');
    const [within, setWithin] = useState(8);
    const [small, setSmall] = useState(false);
    const [shown, setShown] = useState(many);
    const asked = useDeferredValue(text);
    const found = useMemo(() => {
        const words = asked.toLowerCase().split(/\s+/).filter(Boolean);
        const holds = (line: string) => words.every(word => line.toLowerCase().includes(word));
        return reachable
            .filter(({ node, points }) => points <= within && (small || node.kind !== Kind.small) && (holds(node.name) || node.stats.some(holds)))
            .sort((a, b) => a.points - b.points || b.node.kind - a.node.kind || a.node.name.localeCompare(b.node.name));
    }, [reachable, asked, within, small]);
    return (
        <>
            <div className='bar'>
                <div className='field'><label htmlFor='plan-find'>Find by name or stat</label><input id='plan-find' className='plain' type='search' placeholder='cold resistance' value={text} onChange={event => { setText(event.target.value); setShown(many); }} /></div>
                <div className='field'><label htmlFor='plan-within'>Points away at most</label>
                    <select id='plan-within' className='plain' value={within} onChange={event => { setWithin(Number(event.target.value)); setShown(many); }}>
                        {[3, 5, 8, 12, 20].map(points => <option key={points} value={points}>{points}</option>)}<option value={10000}>Any</option>
                    </select>
                </div>
                <label><input type='checkbox' checked={small} onChange={event => { setSmall(event.target.checked); setShown(many); }} /> Small passives too</label>
            </div>
            <p role='status' className='quiet'>{found.length === 0 ? 'Nothing matches this near. Allow more points, or search for something else.' : `${formatWhole(found.length)} found, the nearest first. Points are for that one alone, from what is taken and planned now.`}</p>
            <ul className='plain-list plan-found'>
                {found.slice(0, shown).map(({ node, points }) => (
                    <li key={node.id}>
                        <button type='button' className={`tree-pick ${wanted.has(node.id) ? 'added' : ''}`} aria-pressed={wanted.has(node.id)} onClick={() => { onWant(node.id); onShow(node); }}>
                            <strong>{node.name}</strong> <small>{points === 0 ? 'on the route' : `${points} ${points === 1 ? 'point' : 'points'}`}{node.kind !== Kind.notable && `, ${kindNames[node.kind].toLowerCase()}`}{wanted.has(node.id) && ', wanted'}</small>
                            {node.stats.map(stat => <span key={stat}>{stat}</span>)}
                        </button>
                    </li>
                ))}
            </ul>
            {found.length > shown && <Button size='small' variant='outline' tone='neutral' label='Show more' onClick={() => setShown(shown + many)} />}
        </>
    );
};
