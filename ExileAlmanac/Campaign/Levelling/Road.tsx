import { formatClock } from '../../Atlas/Bests/times';
import { formatDuration, plural } from '../../Ui/format';
import { AreaNoteEditor } from './AreaNoteEditor';
import { AreaProgress } from './Guiding/AreaProgress';
import type { GuideArea, GuideRoute } from './Guiding/Guiding';

export type NotesByArea = Map<string, string>;

const progressClass: Record<AreaProgress, string> = {
    [AreaProgress.ahead]: 'ahead',
    [AreaProgress.skipped]: 'skipped',
    [AreaProgress.entered]: 'entered',
    [AreaProgress.here]: 'here'
};

/** Arrival against the earlier character, in words, so it does not rest on colour or a sign. */
export const formatArrival = (now: number, then: number) => now === then ? 'at the same time' : `${formatClock(Math.abs(now - then))} ${now > then ? 'later' : 'earlier'}`;

export const stay = (area: GuideArea) => [
    area.reached.level > 0 && `level ${area.reached.level} on arrival`,
    `${formatDuration(area.seconds)} there`,
    area.visits > 1 && `went in ${area.visits} times`
].filter(Boolean).join(', ');

const Stop = ({ area, current, next, longest, note }: { area: GuideArea; current: string; next: boolean; longest: number; note?: string }) => {
    const here = area.progress === AreaProgress.here;
    return (
        <li className={`stop ${next ? 'next' : progressClass[area.progress]}`} aria-current={here ? 'location' : undefined}>
            <p className='stop-clock'><span className='sr-only'>Reached at </span>{formatClock(area.reached.seconds)}</p>
            <div className='stop-body'>
                <div className='stop-name'>
                    <h3>{area.name}</h3>
                    {here && <span className='stop-tag'>{current} is here</span>}
                    {next && <span className='stop-tag'>Next up</span>}
                    {area.progress === AreaProgress.skipped && !next && <span className='stop-tag'>Not entered yet</span>}
                </div>
                <p className='stop-facts'>{stay(area)}{area.deaths > 0 && <>, <span className='bad'>{plural(area.deaths, 'death')}</span></>}</p>
                <div className='stop-time' aria-hidden='true'><span style={{ width: `${Math.max(0.5, (area.seconds / longest) * 100)}%` }} /></div>
                {area.reachedNow && <p className='stop-now'>{current} came here {formatArrival(area.reachedNow.seconds, area.reached.seconds)}{area.reachedNow.level > 0 && `, at level ${area.reachedNow.level}`}</p>}
                {area.untaken.length > 0 && <ul className='takings' aria-label={`Rewards ${current} has not taken here`}>{area.untaken.map((reward, index) => <li key={`${reward}-${index}`}>{reward}</li>)}</ul>}
                <AreaNoteEditor code={area.code} name={area.name} text={note} />
            </div>
        </li>
    );
};

/** Areas in the order they were entered, cut where the act changes. An act returned to later is a leg of its own. */
const legsOf = (areas: GuideArea[]) => areas.reduce<GuideArea[][]>((legs, area) => {
    const leg = legs[legs.length - 1];
    if (leg?.[0].act === area.act) leg.push(area);
    else legs.push([area]);
    return legs;
}, []);

/** The earlier character's way as a road: one stop per area, act by act, open where the current character is. */
export const Road = ({ route, current, notes }: { route: GuideRoute; current: string; notes: NotesByArea }) => {
    const longest = Math.max(1, ...route.areas.map(area => area.seconds));
    const legs = legsOf(route.areas);
    const isOpen = (leg: GuideArea[]) => leg.some(area => area.progress === AreaProgress.here || area.code === route.nextCode);
    const anyOpen = legs.some(isOpen);
    return (
        <div className='road'>{legs.map((leg, index) => {
            const untaken = leg.reduce((sum, area) => sum + area.untaken.length, 0);
            const entered = leg.filter(area => area.reachedNow).length;
            return (
                <details key={`${route.character}-${leg[0].code}`} open={isOpen(leg) || (!anyOpen && index === 0)}>
                    <summary>
                        <span className='leg-name'>Act {leg[0].act}</span>
                        <span>from {formatClock(leg[0].reached.seconds)}{leg[0].reached.level > 0 && `, level ${leg[0].reached.level}`}</span>
                        <span>{current} has entered {entered} of {plural(leg.length, 'area')}</span>
                        {untaken > 0 && <span className='leg-takings'>{plural(untaken, 'reward')} not taken</span>}
                    </summary>
                    <ol>{leg.map(area => <Stop key={area.code} area={area} current={current} next={area.code === route.nextCode} longest={longest} note={notes.get(area.code)} />)}</ol>
                </details>
            );
        })}</div>
    );
};
