import { useState } from 'react';
import { Link } from 'react-router-dom';
import { formatDateTime, plural } from '../../../Ui/format';
import { Figure, Figures, Page, Section } from '../../../Ui/Page';
import { Notice, QueryView } from '../../../Ui/QueryView';
import { MyRewardChecklists, type RewardChecklist, type RewardRow } from './Checking';
import { RewardAction } from './RewardAction';
import { RewardState } from './RewardState';

const names: Record<RewardState, string> = {
    [RewardState.visited]: 'You were there',
    [RewardState.notVisited]: 'Not been there yet',
    [RewardState.taken]: 'Taken'
};

const Reward = ({ character, row }: { character: string; row: RewardRow }) => (
    <li className='reward-row'>
        <div>
            <strong>{row.gives ?? (row.choice || 'Choice reward')}</strong>
            <p>{row.areaName} · {row.how}</p>
            <p className='quiet'>
                {names[row.state]}
                {row.ticked && ' · Your tick'}
                {row.guessed && ' · Guess from points in the log'}
                {row.sessionId && row.receivedAt && <> · <Link to={`/sessions/${row.sessionId}`}>{formatDateTime(row.receivedAt)}</Link></>}
            </p>
            {row.choices.length > 0 && !row.choice && <p className='quiet'>{row.choices.join(' or ')}</p>}
        </div>
        <RewardAction character={character} row={row} />
    </li>
);

const Checklist = ({ list }: { list: RewardChecklist }) => {
    const acts = [...new Set(list.rows.map(row => row.act))];
    return (
        <>
            <Section title='Reward totals' note='Taken includes ticks and log matches. Open totals do not include bonuses you still have to choose.'>
                <Figures>{list.totals.filter(total => total.taken || total.open).map(total => (
                    <Figure key={`${total.name}-${total.unit}`} label={total.name} value={`${total.taken}${total.unit}`} unit={`of ${total.taken + total.open}${total.unit} · ${total.open}${total.unit} open`} />
                ))}</Figures>
                {list.openChoices > 0 && <p className='quiet'>{plural(list.openChoices, 'choice reward')} open.</p>}
            </Section>
            {acts.map(act => (
                <Section key={act} title={`Act ${act}`}>
                    <ul className='plain-list'>
                        {list.rows.filter(row => row.act === act).sort((one, other) => one.state - other.state).map(row => <Reward key={row.id} character={list.id} row={row} />)}
                    </ul>
                </Section>
            ))}
            {list.unplaced.length > 0 && <Section title='Points and rewards the almanac could not place'>
                <ul className='plain-list'>{list.unplaced.map((entry, index) => (
                    <li key={`${entry.sessionId}-${index}`}>{entry.text}{entry.areaName && ` · ${entry.areaName}`} · <Link to={`/sessions/${entry.sessionId}`}>{formatDateTime(entry.at)}</Link></li>
                ))}</ul>
            </Section>}
        </>
    );
};

export const RewardsPage = () => {
    const [chosen, setChosen] = useState('');
    const [lists] = MyRewardChecklists.use();
    const list = lists.data?.find(one => one.id === chosen) ?? lists.data?.[0];
    return (
        <Page title='Permanent rewards' lead='Since patch 1.0 the game only logs passive points. Tick the other rewards you have taken.' actions={lists.data?.length > 1 && (
            <div className='field'>
                <label htmlFor='reward-character'>Character</label>
                <select id='reward-character' className='plain' value={list?.id} onChange={event => setChosen(event.target.value)}>
                    {lists.data.map(one => <option key={one.id}>{one.id}</option>)}
                </select>
            </div>
        )}>
            <QueryView result={{ ...lists, data: list ? [list] : [] }} empty={<Notice title='No characters yet' actions={<Link to='/log'>Go to the game log</Link>}>Choose which characters are yours to start a checklist.</Notice>}>
                {([shown]) => <Checklist key={shown.id} list={shown} />}
            </QueryView>
        </Page>
    );
};
