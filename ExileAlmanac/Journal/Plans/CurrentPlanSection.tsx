import { Link } from 'react-router-dom';
import { Section } from '../../Ui/Page';
import { AllPlans } from './Listing/Listing';
import { PlanSteps } from './PlanSteps';
import { TimeTrack } from './TimeTrack';

/** The current plan in short. Shows nothing without one. */
export const CurrentPlanSection = () => {
    const [plans] = AllPlans.use();
    const plan = plans.data?.find(candidate => candidate.current);
    if (!plan) return null;
    return (
        <Section title='Your plan' note={<Link to='/plan'>Open the plan</Link>}>
            <TimeTrack minutes={plan.minutes} outlook={plan.outlook} played={plan.secondsPlayed} mapCounts={plan.steps.map(step => step.target)} />
            <PlanSteps plan={plan} brief />
        </Section>
    );
};
