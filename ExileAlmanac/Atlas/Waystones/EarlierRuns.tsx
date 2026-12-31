import { Link } from 'react-router-dom';
import { formatDate, plural } from '../../Ui/format';
import { Figure, Figures, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { PacePerMap } from '../Bests/Pace/Pace';
import { formatClock } from '../Bests/times';
import { AllRuns } from '../Runs/Listing/Listing';

const shown = 5;

/** The player's own history in the map they mean to open. The waystone does not name it, so they pick it. */
export const EarlierRuns = ({ map, onMap }: { map: string; onMap: (name: string) => void }) => {
    const [pace] = PacePerMap.use();
    const [runs] = AllRuns.use();
    return (
        <Section title='Your earlier runs' note='A copied waystone does not say which map it opens, so pick the map yourself.'>
            <QueryView result={pace} empty={<Notice title='No maps yet'>Your maps show up here once the almanac has read them from the <Link to='/log'>game log</Link>.</Notice>}>
                {maps => {
                    const own = maps.find(candidate => candidate.areaName === map);
                    const earlier = (runs.data ?? []).filter(run => run.areaCode === own?.id);
                    const deaths = earlier.reduce((sum, run) => sum + run.deaths, 0);
                    return (
                        <>
                            <div className='bar'><div className='field'>
                                <label htmlFor='waystone-map'>Map</label>
                                <select id='waystone-map' className='plain' value={own ? map : ''} onChange={event => onMap(event.target.value)}>
                                    <option value=''>Pick a map you have run</option>
                                    {[...maps].sort((one, other) => one.areaName.localeCompare(other.areaName)).map(option => <option key={option.id} value={option.areaName}>{option.areaName}</option>)}
                                </select>
                            </div></div>
                            {map && !own && <p className='quiet'>You have no recorded runs of {map}.</p>}
                            {own && earlier.length > 0 && (
                                <>
                                    <Figures>
                                        <Figure label='Runs' value={earlier.length} />
                                        <Figure label='Deaths' value={deaths} tone={deaths > 0 ? 'bad' : undefined} />
                                        {typeof own.medianSeconds === 'number' && <Figure label='Usual time' value={formatClock(own.medianSeconds)} />}
                                        {typeof own.fastestSeconds === 'number' && <Figure label='Fastest' value={formatClock(own.fastestSeconds)} unit={`level ${own.fastestLevel}`} />}
                                    </Figures>
                                    <ul className='plain-list earlier-runs'>{earlier.slice(0, shown).map(run => (
                                        <li key={run.id}>
                                            <span>{formatDate(run.startedAt)}</span>
                                            <span className='num'>{formatClock(run.seconds)}</span>
                                            <span className='quiet'>area level {run.areaLevel}, {run.character || 'character not known'}</span>
                                            <span className={run.deaths > 0 ? 'bad' : 'quiet'}>{run.deaths > 0 ? plural(run.deaths, 'death') : 'no deaths'}</span>
                                            {run.note && <q>{run.note}</q>}
                                        </li>
                                    ))}</ul>
                                    <p className='quiet'>{earlier.length > shown ? `The latest ${shown} of ${earlier.length}. ` : ''}{own.counted < 3 && 'Fewer than three times count, so the usual time says little yet. '}<Link to='/maps'>All maps</Link></p>
                                </>
                            )}
                        </>
                    );
                }}
            </QueryView>
        </Section>
    );
};
