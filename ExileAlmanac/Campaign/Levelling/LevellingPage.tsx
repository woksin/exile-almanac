import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { formatClock } from '../../Atlas/Bests/times';
import { plural } from '../../Ui/format';
import { Figure, Figures, Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { AreaNoteEditor } from './AreaNoteEditor';
import { AreaProgress } from './Guiding/AreaProgress';
import { CurrentGuide, type GuideRoute, type LevellingGuide } from './Guiding/Guiding';
import { AllAreaNotes } from './Notes/Notes';
import { formatArrival, type NotesByArea, Road, stay } from './Road';

const NextUp = ({ guide, route, notes }: { guide: LevellingGuide; route: GuideRoute; notes: NotesByArea }) => {
    const next = route.areas.find(area => area.code === route.nextCode);
    const note = next && notes.get(next.code);
    return (
        <div className='next-up' aria-live='polite'>
            <p className='next-label'>{next ? 'Next up' : guide.reachedMaps ? 'Campaign done' : 'End of the road'}</p>
            <h2>{next ? next.name : guide.reachedMaps ? `${guide.id} has reached maps` : `${route.character} went no further from here`}</h2>
            {next && <p>{route.character} went there at {formatClock(next.reached.seconds)}: {stay(next)}{next.deaths > 0 && <>, <span className='bad'>{plural(next.deaths, 'death')}</span></>}.</p>}
            {!next && <p>{guide.reachedMaps ? `Anything ${route.character} took that ${guide.id} has not is still listed below.` : 'Areas not entered yet are still marked on the way below.'}</p>}
            {next && next.untaken.length > 0 && <ul className='takings' aria-label={`Rewards ${route.character} took there`}>{next.untaken.map((reward, index) => <li key={`${reward}-${index}`}>{reward}</li>)}</ul>}
            {note && <p className='area-note'><span className='sr-only'>Your note: </span>{note}</p>}
        </div>
    );
};

const Here = ({ guide, notes }: { guide: LevellingGuide; notes: NotesByArea }) => (
    <div className='you-are-here'>
        <p className='next-label'>{guide.id} was last in</p>
        <h3>{guide.areaName}</h3>
        <AreaNoteEditor key={guide.areaCode} code={guide.areaCode} name={guide.areaName} text={notes.get(guide.areaCode)} />
    </div>
);

/** Rewards the current character has gone past, or that were not tied to an area on the way. */
const leftBehind = (route: GuideRoute) => [
    ...route.areas.filter(area => (area.progress === AreaProgress.entered || area.progress === AreaProgress.skipped) && area.code !== route.nextCode).flatMap(area => area.untaken.map(text => ({ act: area.act, areaName: area.name, text }))),
    ...route.untakenElsewhere
];

const Following = ({ guide, notes }: { guide: LevellingGuide; notes: NotesByArea }) => {
    const [chosen, setChosen] = useState('');
    const route = guide.routes.find(candidate => candidate.character === chosen) ?? guide.routes[0];
    const here = route.areas.find(area => area.progress === AreaProgress.here);
    const behind = leftBehind(route);
    return (
        <>
            <div className='bar'><div className='field'>
                <label htmlFor='levelling-earlier'>Compare {guide.id} with</label>
                <select id='levelling-earlier' className='plain' value={route.character} onChange={event => setChosen(event.target.value)}>
                    {guide.routes.map(other => <option key={other.character} value={other.character}>{other.character}{other.reachedMaps ? ', reached maps' : `, ${plural(other.areas.length, 'area')}`}</option>)}
                </select>
            </div></div>
            <div className='waypoint'>
                <NextUp guide={guide} route={route} notes={notes} />
                {!guide.reachedMaps && <Here guide={guide} notes={notes} />}
            </div>
            <Figures>
                {here?.reachedNow && <Figure label={`Came to ${here.name}`} value={formatArrival(here.reachedNow.seconds, here.reached.seconds)} unit={`${here.reachedNow.seconds === here.reached.seconds ? 'as' : 'than'} ${route.character}`} />}
                {here?.reachedNow && here.reachedNow.level > 0 && here.reached.level > 0 && <Figure label='Level on arrival there' value={here.reachedNow.level} unit={`${route.character} was ${here.reached.level}`} />}
                <Figure label={`Areas of ${route.character} entered`} value={route.areas.filter(area => area.reachedNow).length} unit={`of ${route.areas.length}`} />
            </Figures>
            {behind.length > 0 && (
                <Section title='Check you did not leave these behind' note={`${route.character} got them; the log has not shown ${guide.id} getting them there.`}>
                    <ul className='plain-list behind'>{behind.map((reward, index) => <li key={`${reward.areaName}-${reward.text}-${index}`}><strong>{reward.text}</strong> <span className='quiet'>{reward.act > 0 && `Act ${reward.act}, `}{reward.areaName}</span></li>)}</ul>
                </Section>
            )}
            <Section title={`The way ${route.character} went`} note='In the order each area was first entered. Bars show time spent.'>
                <Road route={route} current={guide.id} notes={notes} />
                {route.onlyNow.length > 0 && <p className='road-foot'>{guide.id} has also been in {plural(route.onlyNow.length, 'area')} where {route.character} never went: {route.onlyNow.join(', ')}.</p>}
                <p className='road-foot'>Times are time played up to the first map, towns included, so breaks do not count. An area’s time and deaths are all its visits together. This is one way you went before, not the shortest one, and the log does not say whether an area was finished. Area by area time differences are on the <Link to='/campaign'>Campaign page</Link>.</p>
            </Section>
        </>
    );
};

const FirstCharacter = ({ guide, notes }: { guide: LevellingGuide; notes: NotesByArea }) => (
    <>
        <Notice title={`${guide.id} is leading the way`}>
            There is no earlier character in your log to compare with. Once you play a second one, this page lays it beside {guide.id}, area by area: when each was reached, at what level, how long it took, deaths, rewards you have not picked up yet, and where to go next. Notes you write now will be waiting there.
        </Notice>
        <div className='waypoint alone'><Here guide={guide} notes={notes} /></div>
    </>
);

export const LevellingPage = () => {
    const [guides] = CurrentGuide.use();
    const [written] = AllAreaNotes.use();
    const notes = useMemo<NotesByArea>(() => new Map((written.data ?? []).map(note => [String(note.id), note.text])), [written.data]);
    return (
        <Page title='Levelling guide' lead='The character you play now, beside one you played before. The guide is your own past way through the campaign, and it moves along as you play.'>
            <QueryView result={guides} empty={<Notice title='No campaign yet' actions={<Link to='/log'>Choose your characters</Link>}>The guide starts once a character of yours has played the campaign in the log you gave the almanac.</Notice>}>
                {([guide]) => guide.routes.length > 0 ? <Following key={guide.id} guide={guide} notes={notes} /> : <FirstCharacter guide={guide} notes={notes} />}
            </QueryView>
        </Page>
    );
};
