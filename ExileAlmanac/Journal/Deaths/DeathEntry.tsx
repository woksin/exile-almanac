import { useId, useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { formatDateTime, formatDuration, plural } from '../../Ui/format';
import { KindLabel } from '../../Ui/KindLabel';
import { AreaKind } from '../Areas/AreaKind';
import { ExplainDeath } from './Explaining/Explaining';
import { NextStep } from './Stories/NextStep';
import type { DeathStory } from './Stories/Stories';

const isKnown = (value?: number): value is number => typeof value === 'number';

const levels = ({ characterLevel, areaLevel }: DeathStory) => {
    if (characterLevel === 0) return `Area level ${areaLevel}, your level not known`;
    const gap = areaLevel - characterLevel;
    return `Level ${characterLevel} in a level ${areaLevel} area, ${gap === 0 ? 'the same' : `${plural(Math.abs(gap), 'level')} ${gap > 0 ? 'below it' : 'above it'}`}`;
};

const before = ({ earlierHere, earlierHereByOthers, character }: DeathStory) => {
    if (earlierHere + earlierHereByOthers === 0) return 'First death there';
    return `${plural(earlierHere + earlierHereByOthers, 'death')} there before: ${earlierHere} by ${character}${earlierHereByOthers > 0 ? `, ${earlierHereByOthers} by your other characters` : ''}`;
};

/** The time around the death that the level took. The log has no experience, so this is as near to a cost as it gets. */
const cost = ({ secondsSinceLevel, secondsToNextLevel, levelBeforeSeconds }: DeathStory) => {
    const since = isKnown(secondsSinceLevel) ? `${formatDuration(secondsSinceLevel)} after the last level` : 'Last level not known';
    if (!isKnown(secondsToNextLevel)) return `${since}, no level since`;
    const whole = isKnown(secondsSinceLevel) ? `. That level took ${formatDuration(secondsSinceLevel + secondsToNextLevel)}${isKnown(levelBeforeSeconds) ? `, the one before ${formatDuration(levelBeforeSeconds)}` : ''}` : '';
    return `${since}, the next came ${formatDuration(secondsToNextLevel)} later${whole}`;
};

const next = ({ next: step, nextAreaName, backAfterSeconds }: DeathStory) => {
    const back = isKnown(backAfterSeconds) ? `, back in after ${formatDuration(backAfterSeconds)}` : ' and did not go back in that session';
    switch (step) {
        case NextStep.carriedOn: return 'Carried on in the area';
        case NextStep.wentBackIn: return `Went straight back in${isKnown(backAfterSeconds) ? `, after ${formatDuration(backAfterSeconds)}` : ''}`;
        case NextStep.wentToSafety:
        case NextStep.wentElsewhere: return `Went to ${nextAreaName}${back}`;
        case NextStep.stoppedPlaying: return 'Stopped playing';
        default: return 'Not known yet';
    }
};

/** Opens the waystone rules with this death as the reason and its map picked. */
const ruleFor = ({ areaName, cause, lesson }: DeathStory) =>
    `/waystones?${new URLSearchParams({ map: areaName, reason: [`Died in ${areaName}${cause && `: ${cause}`}`, lesson].filter(Boolean).join('. ').slice(0, 300) }).toString()}`;

const Fact = ({ label, children }: { label: string; children: React.ReactNode }) => <div><dt className='quiet' style={{ fontSize: '0.92rem' }}>{label}</dt><dd>{children}</dd></div>;

export const DeathEntry = ({ death, causes }: { death: DeathStory; causes: string[] }) => {
    const id = useId();
    const [editing, setEditing] = useState(false);
    const [cause, setCause] = useState('');
    const [lesson, setLesson] = useState('');
    const [message, setMessage] = useState('');
    const [command] = ExplainDeath.use();
    const open = () => {
        setCause(death.cause);
        setLesson(death.lesson);
        setMessage('');
        setEditing(true);
    };
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(command, { deathId: death.id, cause, lesson }).execute();
        setMessage(failure(result));
        if (result.isSuccess) setEditing(false);
    };
    return (
        <li className='offer'>
            <div style={{ display: 'flex', flexWrap: 'wrap', justifyContent: 'space-between', gap: '0.25rem 1.5rem', alignItems: 'baseline' }}>
                <h3><KindLabel kind={death.kind}>{death.areaName}</KindLabel></h3>
                <span className='quiet'>{death.character}, <Link to={`/sessions/${String(death.sessionId)}`}>{formatDateTime(death.at)}</Link></span>
            </div>
            <dl style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(min(100%, 17rem), 1fr))', gap: '0.5rem 1.5rem', margin: '0.5rem 0' }}>
                <Fact label='Levels'>{levels(death)}</Fact>
                <Fact label='When'>{formatDuration(death.secondsInArea)} into the area, {formatDuration(death.secondsInSession)} into the session{isKnown(death.secondsSinceDeath) ? `, ${formatDuration(death.secondsSinceDeath)} after the last death` : ', first death of it'}</Fact>
                <Fact label='Before'>{before(death)}</Fact>
                <Fact label='What the level took'>{cost(death)}</Fact>
                <Fact label='What you did next'>{next(death)}</Fact>
            </dl>
            {death.cause && <p><strong>{death.cause}</strong>{death.lesson && <>. <span className='quiet'>{death.lesson}</span></>}</p>}
            {!editing && (
                <div className='page-actions'>
                    <Button text size='small' label={death.cause ? 'Edit cause' : 'Write what killed you'} aria-label={`${death.cause ? 'Edit the cause of' : 'Write what caused'} the death in ${death.areaName}, ${formatDateTime(death.at)}`} onClick={open} />
                    {death.kind === AreaKind.map && <Link to={ruleFor(death)} aria-label={`Make a waystone rule from the death in ${death.areaName}, ${formatDateTime(death.at)}`}>Make a waystone rule</Link>}
                </div>
            )}
            {editing && (
                <form className='bar' onSubmit={event => void submit(event)}>
                    <div className='field' style={{ flex: '1 1 12rem' }}>
                        <label htmlFor={`${id}-cause`}>What killed you</label>
                        <input id={`${id}-cause`} className='plain' required maxLength={80} list={`${id}-causes`} autoFocus value={cause} onChange={event => setCause(event.target.value)} />
                        <datalist id={`${id}-causes`}>{causes.map(earlier => <option key={earlier} value={earlier} />)}</datalist>
                    </div>
                    <div className='field' style={{ flex: '2 1 14rem' }}>
                        <label htmlFor={`${id}-lesson`}>What to do differently (optional)</label>
                        <input id={`${id}-lesson`} className='plain' maxLength={500} value={lesson} onChange={event => setLesson(event.target.value)} />
                    </div>
                    <Button type='submit' label='Save' />
                    <Button type='button' text label='Cancel' onClick={() => setEditing(false)} />
                    {message && <p role='alert' className='bad'>{message}</p>}
                </form>
            )}
        </li>
    );
};
