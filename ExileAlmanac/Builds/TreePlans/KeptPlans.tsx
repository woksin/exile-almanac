import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { failure } from '../../Ui/failure';
import { formatDateTime } from '../../Ui/format';
import { QueryView } from '../../Ui/QueryView';
import { DropTreePlan } from './Dropping';
import { PlansOfCharacter, type TreePlan } from './Listing';
import { ProgressOfCharacter, type TreePlanProgress } from './Progress';

const progressText = (plan: TreePlan, progress: TreePlanProgress | undefined) => plan.planned.length === 0
    ? 'Only drops passives'
    : progress && progress.taken > 0 ? `${progress.taken} of ${progress.planned} taken by version ${progress.version}` : `${plan.planned.length} to take, none in a version saved since`;

const Kept = ({ plan, progress, onOpen }: { plan: TreePlan; progress?: TreePlanProgress; onOpen: (plan: TreePlan) => void }) => {
    const [message, setMessage] = useState('');
    const [drop] = DropTreePlan.use();
    const [confirm] = useConfirmationDialog('Put this plan away?', `The plan ${plan.name} leaves the list. Your build versions stay.`, DialogButtons.YesNo);
    const putAway = async () => {
        if (await confirm() !== DialogResult.Yes) return;
        setMessage(failure(await Object.assign(drop, { treePlanId: plan.id }).execute()));
    };
    return (
        <li style={{ marginBottom: '0.6rem', overflowWrap: 'anywhere' }}>
            <strong>{plan.name}</strong> <span className='quiet'>{plan.class}, {progressText(plan, progress)}, kept {formatDateTime(plan.keptAt)}</span>{' '}
            <Button size='small' variant='outline' tone='neutral' label='Open' aria-label={`Open the plan ${plan.name}`} onClick={() => onOpen(plan)} />{' '}
            <Button size='small' text label='Put away' aria-label={`Put the plan ${plan.name} away`} onClick={() => void putAway()} />
            {message && <p role='alert' className='bad'>{message}</p>}
        </li>
    );
};

/** The plans the player kept, with how far later versions got. */
export const KeptPlans = ({ character, onOpen }: { character: string; onOpen: (plan: TreePlan) => void }) => {
    const [plans] = PlansOfCharacter.use({ character });
    const [progress] = ProgressOfCharacter.use({ character });
    return (
        <>
            <h3>Kept plans</h3>
            <QueryView result={plans} empty={<p className='quiet'>None yet. Pick passives below, then keep the plan under a name.</p>}>
                {all => <ul className='plain-list'>{all.map(plan => <Kept key={String(plan.id)} plan={plan} progress={progress.data.find(one => String(one.id) === String(plan.id))} onOpen={onOpen} />)}</ul>}
            </QueryView>
        </>
    );
};
