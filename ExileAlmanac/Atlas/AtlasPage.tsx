import { useMemo, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { UnitPicker } from '../Market/UnitPicker';
import { useMarket } from '../Market/useMarket';
import { formatAmount, formatDuration, formatWhole } from '../Ui/format';
import { Figure, Figures, Page, Section } from '../Ui/Page';
import { Notice, QueryView } from '../Ui/QueryView';
import { statsPerMap } from './mapStats';
import { RunRow } from './RunRow';
import { AllRuns } from './Runs/Listing/Listing';
import { RunTimes } from './RunTimes';
import { StrategyResults } from './Strategies/Listing/Listing';
import { StrategySection } from './StrategySection';

const step = 25;

export const AtlasPage = () => {
    const { money } = useMarket();
    const [runs] = AllRuns.use();
    const [strategies] = StrategyResults.use();
    const [shown, setShown] = useState(step);
    const maps = useMemo(() => statsPerMap(runs.data ?? []), [runs.data]);
    return (
        <Page title='Maps' lead='Every map from first portal to last, put together from the game log.' actions={<UnitPicker />}>
            <StrategySection strategies={strategies.data ?? []} money={money} />
            <QueryView result={runs} empty={<Notice title='No maps yet'>Maps show up here by themselves once one of your characters opens a waystone.</Notice>}>
                {all => (
                    <>
                        <Section title='Runs'>
                            <Figures>
                                <Figure label='Maps' value={formatWhole(all.length)} />
                                <Figure label='Time inside' value={formatDuration(all.reduce((sum, run) => sum + run.seconds, 0))} />
                                <Figure label='Without dying' value={`${Math.round(100 * all.filter(run => run.deaths === 0).length / all.length)}%`} />
                                <Figure label='Different maps' value={formatWhole(maps.length)} />
                            </Figures>
                            <div style={{ margin: '1.2rem 0' }}><RunTimes runs={all} /></div>
                            <div className='table-scroll'><table className='ledger'>
                                <thead><tr><th>Map</th><th className='r'>Level</th><th>Opened</th><th className='r'>Inside</th><th className='r'>Entries</th><th className='r'>Deaths</th><th>Strategy</th><th className='r'>Yield</th><th><span className='sr-only'>Note</span></th></tr></thead>
                                <tbody>{all.slice(0, shown).map(run => <RunRow key={run.id} run={run} money={money} />)}</tbody>
                            </table></div>
                            {all.length > shown && <p style={{ marginTop: '0.8rem' }}><Button outlined label={`Show ${Math.min(step, all.length - shown)} more`} onClick={() => setShown(shown + step)} /></p>}
                        </Section>
                        <Section title='Map by map' note='The middle time inside, so one long run does not hide the usual one.'>
                            <div className='table-scroll'><table className='ledger'>
                                <thead><tr><th>Map</th><th className='r'>Runs</th><th className='r'>Usual time</th><th className='r'>Deaths per run</th><th className='r'>Average yield</th></tr></thead>
                                <tbody>{maps.map(map => <tr key={map.code}><td>{map.name}</td><td className='r'>{map.runs}</td><td className='r'>{formatDuration(map.median)}</td><td className='r'>{map.deaths > 0 ? formatAmount(map.deaths / map.runs) : ''}</td><td className='r'>{map.yields > 0 ? money.format(map.yieldDivine) : ''}</td></tr>)}</tbody>
                            </table></div>
                        </Section>
                    </>
                )}
            </QueryView>
        </Page>
    );
};
