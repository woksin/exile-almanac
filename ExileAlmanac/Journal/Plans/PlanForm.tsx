import { useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { StrategyResults } from '../../Atlas/Strategies/Listing/Listing';
import { failure } from '../../Ui/failure';
import { formatDuration } from '../../Ui/format';
import { EstimateBasis } from './Foreseeing/EstimateBasis';
import { PreviewOfPlan } from './Foreseeing/Foreseeing';
import { AllPlannableAreas, PlannedStep, PlanSession } from './Planning/Planning';
import { PlanStepKind } from './Planning/PlanStepKind';
import { basisWords, verdict } from './planWords';
import { TimeTrack } from './TimeTrack';

interface Draft { key: number; kind: PlanStepKind; number: string; strategyId: string; text: string }

const presets = [30, 60, 90, 120, 180];
const nobody = '00000000-0000-0000-0000-000000000000';
const kinds = [
    { kind: PlanStepKind.maps, label: 'Run maps', number: '5' },
    { kind: PlanStepKind.level, label: 'Reach a level', number: '' },
    { kind: PlanStepKind.area, label: 'Enter an area', number: '' },
    { kind: PlanStepKind.own, label: 'Something else', number: '' }
];

/** How long the player has and what they want, with the verdict while they write. */
export const PlanForm = () => {
    const [minutes, setMinutes] = useState('60');
    const [steps, setSteps] = useState<Draft[]>([{ key: 0, kind: PlanStepKind.maps, number: '5', strategyId: nobody, text: '' }]);
    const [message, setMessage] = useState('');
    const nextKey = useRef(1);
    const [strategies] = StrategyResults.use();
    const [areas] = AllPlannableAreas.use();
    const [command] = PlanSession.use();
    const available = Number(minutes) || 0;
    // The player's words do not change the time, so typing them does not ask again.
    const [preview] = PreviewOfPlan.use({ minutes: Math.round(available), steps: JSON.stringify(steps.map(step => ({ kind: step.kind, number: Math.round(Number(step.number)) || 0, strategyId: step.strategyId, text: '' }))) });
    const outlook = preview.data?.[0]?.outlook;
    const words = outlook && outlook.steps.length === steps.length && verdict(outlook, available);

    const change = (key: number, values: Partial<Draft>) => setSteps(current => current.map(step => step.key === key ? { ...step, ...values } : step));
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const planned = steps.map(step => Object.assign(new PlannedStep(), { kind: step.kind, number: Number(step.number) || 0, strategyId: Guid.parse(step.strategyId), text: step.text }));
        setMessage(failure(await Object.assign(command, { planId: Guid.create(), minutes: available, steps: planned }).execute()));
    };

    return (
        <form className='plan-form' onSubmit={event => void submit(event)}>
            <fieldset>
                <legend>How long do you have?</legend>
                <div className='plan-times'>
                    {presets.map(preset => (
                        <label key={preset}><input type='radio' name='plan-minutes' checked={available === preset} onChange={() => setMinutes(String(preset))} /><span>{formatDuration(preset * 60)}</span></label>
                    ))}
                    <label className='plan-exact'><input className='plain' type='number' min={10} max={720} required value={minutes} onChange={event => setMinutes(event.target.value)} aria-label='Minutes' /> minutes</label>
                </div>
            </fieldset>
            <fieldset>
                <legend>What do you want to do?</legend>
                <ol className='plan-drafts'>
                    {steps.map((step, index) => {
                        const estimate = outlook?.steps[index];
                        const ofStrategy = step.strategyId !== nobody;
                        const idle = ofStrategy && strategies.data?.some(strategy => String(strategy.id) === step.strategyId && !strategy.running);
                        const known = estimate && (step.kind === PlanStepKind.area || step.kind === PlanStepKind.own ? estimate.basis === EstimateBasis.cannotBeTimed : Number(step.number) > 0 && estimate.basis !== EstimateBasis.cannotBeTimed);
                        return (
                            <li key={step.key}>
                                <div className='plan-draft'>
                                    {step.kind === PlanStepKind.maps && <>
                                        <label>Run <input className='plain' type='number' min={1} max={200} required value={step.number} onChange={event => change(step.key, { number: event.target.value })} aria-label='Number of maps' /> maps</label>
                                        {strategies.data?.length > 0 && <label>with <select className='plain' value={step.strategyId} onChange={event => change(step.key, { strategyId: event.target.value })} aria-label='Strategy'>
                                            <option value={nobody}>any strategy</option>
                                            {strategies.data.map(strategy => <option key={String(strategy.id)} value={String(strategy.id)}>{strategy.name}</option>)}
                                        </select></label>}
                                    </>}
                                    {step.kind === PlanStepKind.level && <label>Reach level <input className='plain' type='number' min={2} max={100} required value={step.number} onChange={event => change(step.key, { number: event.target.value })} /></label>}
                                    {step.kind === PlanStepKind.area && <label className='wide'>Enter <input className='plain' list='plan-areas' required maxLength={120} placeholder='Choose an area' value={step.text} onChange={event => change(step.key, { text: event.target.value })} aria-label='Area' /></label>}
                                    {step.kind === PlanStepKind.own && <label className='wide'><input className='plain' required maxLength={120} placeholder='In your own words' value={step.text} onChange={event => change(step.key, { text: event.target.value })} aria-label='What you want to do' /></label>}
                                    <button type='button' className='plan-remove' aria-label={`Remove step ${index + 1}`} onClick={() => setSteps(current => current.filter(other => other.key !== step.key))}>Remove</button>
                                </div>
                                <p>{known ? basisWords(estimate, step.kind, ofStrategy) : '\u00a0'}{idle && <> Maps count towards a strategy only while it runs, so <Link to='/maps'>start it on Maps</Link> first.</>}</p>
                            </li>
                        );
                    })}
                </ol>
                <datalist id='plan-areas'>{areas.data?.map(area => <option key={area.id} value={area.id} />)}</datalist>
                {steps.length < 12 && <div className='plan-add'><span>{steps.length === 0 ? 'Add' : 'And'}</span>{kinds.map(({ kind, label, number }) => (
                    <button key={kind} type='button' onClick={() => { const key = nextKey.current++; setSteps(current => [...current, { key, kind, number, strategyId: nobody, text: '' }]); }}>{label}</button>
                ))}</div>}
            </fieldset>
            <div className='plan-verdict' aria-live='polite'>
                {steps.length === 0 ? <p className='quiet'>Add something you want to do to see whether it fits.</p>
                    : preview.hasExceptions ? <p className='bad'>The estimate could not be worked out. You can still make the plan.</p>
                        : !outlook || !words ? <p className='quiet'>Working it out…</p>
                            : <><h3>{words.title}</h3>{words.rest && <p>{words.rest}</p>}<TimeTrack minutes={available} outlook={outlook} mapCounts={steps.map(step => Number(step.number) || 0)} /></>}
            </div>
            <Button type='submit' label='Make this the plan' disabled={steps.length === 0} />
            {message && <p role='alert' className='bad'>{message}</p>}
        </form>
    );
};
