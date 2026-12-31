import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { KindLabel } from '../../Ui/KindLabel';
import { formatDuration, formatWhole } from '../../Ui/format';
import { Figure, Figures, Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { groupCauses } from './causes';
import { CauseSection } from './CauseSection';
import { DeathEntry } from './DeathEntry';
import { DeadlyAreas } from './Listing/Listing';
import { PatternSection } from './PatternSection';
import { EveryDeath } from './Stories/Stories';

const step = 10;

const DeadliestPlaces = () => {
    const [areas] = DeadlyAreas.use();
    const rows = areas.data ?? [];
    if (rows.length === 0) return null;
    const most = rows[0].deaths.length;
    return (
        <Section title='Deadliest places'>
            <div className='table-scroll'>
                <table className='ledger'>
                    <thead><tr><th>Area</th><th colSpan={2}>Deaths</th><th className='r'>Visits</th><th className='r'>Time there</th></tr></thead>
                    <tbody>
                        {rows.map(area => (
                            <tr key={area.id}>
                                <td><KindLabel kind={area.kind}>{area.areaName}</KindLabel></td>
                                <td className='r' style={{ width: '1.5rem' }}>{area.deaths.length}</td>
                                <td style={{ width: '30%' }}><span style={{ display: 'block', height: '0.6rem', width: `${100 * area.deaths.length / most}%`, background: 'var(--vermilion)' }} /></td>
                                <td className='r'>{area.visits}</td>
                                <td className='r'>{formatDuration(area.secondsPlayed)}</td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
        </Section>
    );
};

export const DeathsPage = () => {
    const [stories] = EveryDeath.use();
    const [shown, setShown] = useState(step);
    return (
        <Page title='Deaths' lead='What led up to each death and what it cost. The log says that you died, never what killed you, so that part is yours to write.'>
            <QueryView result={stories} empty={<Notice title='No deaths recorded'>Either you are playing very well, or the almanac does not know your characters yet. Say which are yours on the Game log page.</Notice>}>
                {deaths => {
                    const known = deaths.filter(death => death.characterLevel > 0);
                    const causes = groupCauses(deaths);
                    return (
                        <>
                            <Figures>
                                <Figure label='Deaths' value={formatWhole(deaths.length)} />
                                <Figure label='In the first minute of an area' value={formatWhole(deaths.filter(death => death.secondsInArea < 60).length)} />
                                <Figure label='While under the area’s level' value={formatWhole(known.filter(death => death.areaLevel > death.characterLevel).length)} unit={known.length < deaths.length ? `of ${known.length} with a known level` : undefined} />
                                <Figure label='With a cause written down' value={formatWhole(deaths.filter(death => death.cause).length)} />
                            </Figures>
                            <Section title='Death by death' note='Newest first. Time between levels is time that character was played, towns included.'>
                                <ul className='plain-list'>{deaths.slice(0, shown).map(death => <DeathEntry key={death.id} death={death} causes={causes.map(cause => cause.name)} />)}</ul>
                                {deaths.length > shown && <p style={{ marginTop: '0.8rem' }}><Button outlined label={`Show ${Math.min(step, deaths.length - shown)} more`} onClick={() => setShown(shown + step)} /></p>}
                            </Section>
                            <CauseSection causes={causes} />
                            <PatternSection />
                            <DeadliestPlaces />
                        </>
                    );
                }}
            </QueryView>
        </Page>
    );
};
