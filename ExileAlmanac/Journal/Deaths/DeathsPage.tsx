import { KindLabel } from '../../Ui/KindLabel';
import { formatDateTime, formatDuration, formatWhole, plural } from '../../Ui/format';
import { Figure, Figures, Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { DeadlyAreas } from './Listing/Listing';

/** How far below or above the area the character was. The game makes monsters harder to hit and hurt when they out-level you. */
const gapText = (characterLevel: number, areaLevel: number) => {
    if (characterLevel === 0) return 'Level not known';
    const gap = areaLevel - characterLevel;
    return gap === 0 ? 'Same level' : gap > 0 ? `${plural(gap, 'level')} under` : `${plural(-gap, 'level')} over`;
};

export const DeathsPage = () => {
    const [areas] = DeadlyAreas.use();
    return (
        <Page title='Deaths' lead='Where your characters died and what the odds looked like. The log says that you died, never what killed you.'>
            <QueryView result={areas} empty={<Notice title='No deaths recorded'>Either you are playing very well, or the almanac does not know your characters yet.</Notice>}>
                {rows => {
                    const deaths = rows.flatMap(area => area.deaths.map(death => ({ ...death, area }))).sort((a, b) => new Date(b.at).getTime() - new Date(a.at).getTime());
                    const early = deaths.filter(death => death.secondsIn < 60).length;
                    const known = deaths.filter(death => death.characterLevel > 0);
                    const under = known.filter(death => death.areaLevel > death.characterLevel).length;
                    const most = rows[0].deaths.length;
                    return (
                        <>
                            <Figures>
                                <Figure label='Deaths' value={formatWhole(deaths.length)} />
                                <Figure label='In the first minute of an area' value={formatWhole(early)} />
                                <Figure label='While under the area’s level' value={formatWhole(under)} unit={known.length < deaths.length ? `of ${known.length} with a known level` : undefined} />
                            </Figures>
                            <div className='columns'>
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
                                <Section title='Latest'>
                                    <div className='table-scroll'>
                                        <table className='ledger'>
                                            <thead><tr><th>When</th><th>Where</th><th>Character</th><th>Against the area</th><th className='r'>Time in</th></tr></thead>
                                            <tbody>
                                                {deaths.slice(0, 40).map((death, index) => (
                                                    <tr key={index}>
                                                        <td className='quiet'>{formatDateTime(death.at)}</td>
                                                        <td>{death.area.areaName}</td>
                                                        <td>{death.character} {death.characterLevel || ''}</td>
                                                        <td>{gapText(death.characterLevel, death.areaLevel)}</td>
                                                        <td className='r'>{formatDuration(death.secondsIn)}</td>
                                                    </tr>
                                                ))}
                                            </tbody>
                                        </table>
                                    </div>
                                </Section>
                            </div>
                        </>
                    );
                }}
            </QueryView>
        </Page>
    );
};
