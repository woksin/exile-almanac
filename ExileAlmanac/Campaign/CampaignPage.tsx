import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { formatDuration } from '../Ui/format';
import { Page, Section } from '../Ui/Page';
import { Notice, QueryView } from '../Ui/QueryView';
import { ActRace } from './ActRace';
import { CampaignRuns, type CampaignRun } from './Listing/Listing';

interface KnownReward { key: string; act: number; area: string; text: string; counts: number[] }

/** Every reward any of the characters has received, with how many times each one got it. */
const compareRewards = (runs: CampaignRun[]) => {
    const known = new Map<string, KnownReward>();
    runs.forEach((run, index) => run.rewards.forEach(reward => {
        const key = `${reward.areaCode}:${reward.text}`;
        const entry = known.get(key) ?? { key, act: reward.act, area: reward.areaName, text: reward.text, counts: runs.map(() => 0) };
        entry.counts[index]++;
        known.set(key, entry);
    }));
    return [...known.values()].sort((one, other) => (one.act || 99) - (other.act || 99) || one.area.localeCompare(other.area));
};

const Areas = ({ runs }: { runs: CampaignRun[] }) => {
    const [chosen, setChosen] = useState(runs[0].id);
    const run = runs.find(candidate => candidate.id === chosen) ?? runs[0];
    const best = new Map<string, number>();
    runs.filter(other => other !== run).forEach(other => other.areas.forEach(area => best.set(area.code, Math.min(best.get(area.code) ?? Infinity, area.seconds))));
    return (
        <Section title='Area by area' note={runs.length > 1 ? 'Compared with your fastest other character.' : undefined}>
            <div className='bar'><div className='field'><label htmlFor='campaign-character'>Character</label><select id='campaign-character' className='plain' value={run.id} onChange={event => setChosen(event.target.value)}>{runs.map(other => <option key={other.id}>{other.id}</option>)}</select></div></div>
            <div className='table-scroll'><table className='ledger'>
                <thead><tr><th>Area</th><th className='r'>Act</th><th className='r'>Time</th>{runs.length > 1 && <th className='r'>Against your best</th>}<th className='r'>Entries</th><th className='r'>Deaths</th></tr></thead>
                <tbody>{run.areas.map(area => {
                    const other = best.get(area.code);
                    const slower = other === undefined ? 0 : area.seconds - other;
                    return <tr key={area.code}><td>{area.name}</td><td className='r'>{area.act}</td><td className='r'>{formatDuration(area.seconds)}</td>{runs.length > 1 && <td className={`r ${slower > 0 ? 'bad' : 'good'}`}>{other === undefined ? '' : slower === 0 ? 'same' : `${formatDuration(Math.abs(slower))} ${slower > 0 ? 'slower' : 'faster'}`}</td>}<td className='r'>{area.visits}</td><td className='r bad'>{area.deaths || ''}</td></tr>;
                })}</tbody>
            </table></div>
        </Section>
    );
};

export const CampaignPage = () => {
    const [runs] = CampaignRuns.use();
    const rewards = useMemo(() => compareRewards(runs.data ?? []), [runs.data]);
    return (
        <Page title='Campaign' lead='How long each act took each character, and which permanent rewards the others got that this one has not.'>
            <QueryView result={runs} empty={<Notice title='No campaign yet' actions={<Link to='/log'>Choose your characters</Link>}>Acts appear once a character of yours has played the campaign in the log you gave the almanac.</Notice>}>
                {all => (
                    <>
                        <Section title='Act by act' note='Time played up to the first map, towns included.'><ActRace runs={all} /></Section>
                        {rewards.length > 0 && (
                            <Section title='Permanent rewards' note='Read from the log. A gap means the log never showed that character getting it, so check it is not still waiting for you.'>
                                <div className='table-scroll'><table className='ledger'>
                                    <thead><tr><th>Reward</th><th>Where</th>{all.map(run => <th key={run.id}>{run.id}</th>)}</tr></thead>
                                    <tbody>{rewards.map(reward => (
                                        <tr key={reward.key}><td>{reward.text}</td><td className='quiet'>{reward.act > 0 ? `Act ${reward.act}, ` : ''}{reward.area}</td>{reward.counts.map((count, index) => <td key={all[index].id} className={count > 0 ? 'good' : 'bad'}>{count > 1 ? `${count} times` : count === 1 ? 'yes' : 'not seen'}</td>)}</tr>
                                    ))}</tbody>
                                </table></div>
                            </Section>
                        )}
                        <Areas runs={all} />
                    </>
                )}
            </QueryView>
        </Page>
    );
};
