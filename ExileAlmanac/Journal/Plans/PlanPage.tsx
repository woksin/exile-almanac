import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { formatDate, formatDuration, formatTime } from '../../Ui/format';
import { Page, Section } from '../../Ui/Page';
import { QueryView } from '../../Ui/QueryView';
import { CloseSessionPlan } from './Closing/Closing';
import { AllPlans, type PlanProgress } from './Listing/Listing';
import { PlanForm } from './PlanForm';
import { PlanSteps } from './PlanSteps';
import { tellAfter, verdict } from './planWords';
import { TimeTrack } from './TimeTrack';

const Track = ({ plan }: { plan: PlanProgress }) => <TimeTrack minutes={plan.minutes} outlook={plan.outlook} played={plan.secondsPlayed} mapCounts={plan.steps.map(step => step.target)} />;

const Current = ({ plan }: { plan: PlanProgress }) => {
    const [command] = CloseSessionPlan.use();
    const [message, setMessage] = useState('');
    const words = verdict(plan.outlook, plan.minutes);
    const made = new Date(plan.plannedAt);
    const close = async () => setMessage(failure(await Object.assign(command, { planId: plan.id }).execute()));
    return (
        <Section title='Your plan' note={`Made at ${formatTime(made)}. ${formatDuration(plan.minutes * 60)} from then is ${formatTime(new Date(made.getTime() + plan.minutes * 60000))}.`}>
            <div className='plan-verdict'>
                <h3>{plan.steps.every(step => step.doneAt) ? 'Everything on the plan is done.' : words.title}</h3>
                {words.rest && !plan.steps.every(step => step.doneAt) && <p>{words.rest}</p>}
                <Track plan={plan} />
            </div>
            <PlanSteps plan={plan} />
            <div className='plan-close'><Button label='I am done for now' onClick={() => void close()} /><p className='quiet'>Closes the plan and puts it beside what you played.</p></div>
            {message && <p role='alert' className='bad'>{message}</p>}
        </Section>
    );
};

const Earlier = ({ plan }: { plan: PlanProgress }) => (
    <details className='plan-earlier'>
        <summary><strong>{formatDate(plan.plannedAt)}, {formatTime(plan.plannedAt)}</strong><span>{plan.steps.filter(step => step.doneAt).length} of {plan.steps.length} done</span><span>{formatDuration(plan.secondsPlayed)} played of {formatDuration(plan.minutes * 60)}</span></summary>
        <p className='plan-told'>{tellAfter(plan).join(' ')}</p>
        <PlanSteps plan={plan} brief />
    </details>
);

export const PlanPage = () => {
    const [plans] = AllPlans.use();
    const current = plans.data?.find(plan => plan.current);
    const past = plans.data?.filter(plan => !plan.current) ?? [];
    const [last, ...earlier] = past;
    return (
        <Page title='Session plan' lead='Say how long you have and what you want to do. The almanac compares it with how you played before, and ticks off what the game log proves.'>
            <QueryView result={plans} empty={<Section title='Plan a session'><PlanForm /></Section>}>
                {() => (
                    <>
                        {current ? <Current key={String(current.id)} plan={current} /> : <Section title='Plan a session'><PlanForm /></Section>}
                        {last && (
                            <Section title='Your last plan' note={`${formatDate(last.plannedAt)}, ${formatTime(last.plannedAt)}`}>
                                <p className='plan-told'>{tellAfter(last).join(' ')}</p>
                                <Track plan={last} />
                                <PlanSteps plan={last} brief />
                            </Section>
                        )}
                        {earlier.length > 0 && <Section title='Earlier plans'>{earlier.map(plan => <Earlier key={String(plan.id)} plan={plan} />)}</Section>}
                    </>
                )}
            </QueryView>
        </Page>
    );
};
