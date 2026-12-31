import { useMemo } from 'react';
import { Link } from 'react-router-dom';
import { Page, Section } from '../Ui/Page';
import { Notice, QueryView } from '../Ui/QueryView';
import { ActRace } from './ActRace';
import { CampaignRuns, type CampaignRun } from './Listing/Listing';
import { SplitSection } from './SplitSection';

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

export const CampaignPage = () => {
    const [runs] = CampaignRuns.use();
    const rewards = useMemo(() => compareRewards(runs.data ?? []), [runs.data]);
    return (
        <Page title='Campaign' lead='How long each act and area took each character, against your own earlier ones, and which permanent rewards the others got that this one has not.'>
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
                        <SplitSection />
                    </>
                )}
            </QueryView>
        </Page>
    );
};
