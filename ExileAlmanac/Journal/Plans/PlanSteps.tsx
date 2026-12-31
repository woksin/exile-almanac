import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { formatTime } from '../../Ui/format';
import type { PlanProgress, StepProgress } from './Listing/Listing';
import { PlanStepKind } from './Planning/PlanStepKind';
import { basisWords, stepTitle } from './planWords';
import { TickPlanStep } from './Ticking/Ticking';
import { WithdrawPlanStepTick } from './Unticking/Unticking';

const Mark = ({ done }: { done: boolean }) => (
    <svg className={done ? 'plan-mark done' : 'plan-mark'} viewBox='0 0 24 24' role='img' aria-label={done ? 'Done' : 'Not done'}>
        <rect x='2.5' y='2.5' width='19' height='19' />
        {done && <path d='M6 12.5 L10.5 17 L20 4.5' />}
    </svg>
);

const Pips = ({ step }: { step: StepProgress }) => step.target > 40
    ? <div className='plan-long'><span style={{ width: `${Math.min(100, 100 * step.done / step.target)}%` }} /></div>
    : <div className='plan-pips' aria-hidden='true'>{Array.from({ length: step.target }, (_, map) => <span key={map} className={map < step.done ? 'done' : undefined} />)}</div>;

/** The plan's steps with what the log proved and what the player ticked off. */
export const PlanSteps = ({ plan, brief }: { plan: PlanProgress; brief?: boolean }) => {
    const [command] = TickPlanStep.use();
    const [withdrawal] = WithdrawPlanStepTick.use();
    const [message, setMessage] = useState('');
    const tick = async (step: number) => setMessage(failure(await Object.assign(command, { planId: plan.id, step }).execute()));
    const withdraw = async (step: number) => setMessage(failure(await Object.assign(withdrawal, { planId: plan.id, step }).execute()));
    return (
        <>
            <ol className='plan-steps'>
                {plan.steps.map((step, index) => (
                    <li key={index} className={step.doneAt ? 'done' : undefined}>
                        <Mark done={!!step.doneAt} />
                        <div>
                            <h3>{stepTitle(step)}</h3>
                            {step.kind === PlanStepKind.maps && <Pips step={step} />}
                            <p>
                                {step.kind === PlanStepKind.maps && <strong>{step.done} of {step.target} done. </strong>}
                                {step.doneAt ? step.tickedByPlayer ? `You ticked this off at ${formatTime(step.doneAt)}.` : `Seen in the log at ${formatTime(step.doneAt)}.`
                                    : !brief && plan.outlook.steps[index] && basisWords(plan.outlook.steps[index], step.kind, step.name.length > 0)}
                            </p>
                        </div>
                        {plan.current && !step.doneAt && <Button severity='secondary' label='Tick off' aria-label={`Tick off: ${stepTitle(step)}`} onClick={() => void tick(index)} />}
                        {plan.current && step.doneAt && step.tickedByPlayer && <Button severity='secondary' text label='Undo' aria-label={`Undo the tick: ${stepTitle(step)}`} onClick={() => void withdraw(index)} />}
                    </li>
                ))}
            </ol>
            {message && <p role='alert' className='bad'>{message}</p>}
        </>
    );
};
