import { useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { UnitPicker } from '../Market/UnitPicker';
import { useMarket } from '../Market/useMarket';
import { formatDuration, formatWhole } from '../Ui/format';
import { Figure, Figures, Page, Section } from '../Ui/Page';
import { Notice, QueryView } from '../Ui/QueryView';
import { statsPerMap } from './mapStats';
import { MapTimes } from './MapTimes';
import { RunRow } from './RunRow';
import { AllRuns } from './Runs/Listing/Listing';
import { RunTimes } from './RunTimes';
import { StrategyResults } from './Strategies/Listing/Listing';
import { StrategySection } from './StrategySection';
import { WaystonesOpened } from './Waystones';

const step = 25;

export const AtlasPage = () => {
    const { money } = useMarket();
    const [runs] = AllRuns.use();
    const [strategies] = StrategyResults.use();
    const [waystones] = WaystonesOpened.use();
    const waystoneOf = useMemo(() => new Map((waystones.data ?? []).filter(use => use.runId).map(use => [use.runId, use])), [waystones.data]);
    const [shown, setShown] = useState(step);
    // One map's runs, when the address names it.
    const only = useSearchParams()[0].get('map');
    const maps = useMemo(() => statsPerMap(runs.data ?? []), [runs.data]);
    return (
        <Page title='Maps' lead='Every map from first portal to last, put together from the game log.' actions={<UnitPicker />}>
            <StrategySection strategies={strategies.data ?? []} money={money} />
            <QueryView result={runs} empty={<Notice title='No maps yet'>Maps show up here by themselves once one of your characters opens a waystone.</Notice>}>
                {every => {
                    const all = only ? every.filter(run => run.areaName === only) : every;
                    return (
                        <>
                            {only && <p className='quiet'>{all.length ? `Only ${only}.` : `No runs of ${only}.`} <Link to='/maps'>Show all maps</Link></p>}
                            <Section title='Runs'>
                                <Figures>
                                    <Figure label='Maps' value={formatWhole(all.length)} />
                                    <Figure label='Time inside' value={formatDuration(all.reduce((sum, run) => sum + run.seconds, 0))} />
                                    <Figure label='Without dying' value={`${Math.round(100 * all.filter(run => run.deaths === 0).length / all.length)}%`} />
                                    <Figure label='Different maps' value={formatWhole(maps.length)} />
                                </Figures>
                                <div style={{ margin: '1.2rem 0' }}><RunTimes runs={all} /></div>
                                <div className='table-scroll'><table className='ledger'>
                                    <thead><tr><th>Map</th><th className='r'>Level</th><th>Opened</th><th className='r'>Inside</th><th className='r'>Entries</th><th className='r'>Deaths</th><th>Strategy</th><th className='r'>Yield</th><th><span className='sr-only'>Edit</span></th></tr></thead>
                                    <tbody>{all.slice(0, shown).map(run => <RunRow key={run.id} run={run} money={money} waystone={waystoneOf.get(run.id)} />)}</tbody>
                                </table></div>
                                {all.length > shown && <p style={{ marginTop: '0.8rem' }}><Button outlined label={`Show ${Math.min(step, all.length - shown)} more`} onClick={() => setShown(shown + step)} /></p>}
                            </Section>
                            <MapTimes stats={only ? maps.filter(map => map.name === only) : maps} money={money} />
                        </>
                    );
                }}
            </QueryView>
        </Page>
    );
};
