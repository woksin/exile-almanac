import { type FormEvent, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { failure } from '../../Ui/failure';
import { KeepTreePlan } from './Keeping';

export type PlanToKeep = Pick<KeepTreePlan, 'character' | 'class' | 'ascendancy' | 'level' | 'wanted' | 'planned' | 'dropped' | 'taken'>;

export const KeepForm = ({ plan, disabled }: { plan: PlanToKeep; disabled: boolean }) => {
    const [name, setName] = useState('');
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState('');
    const [command] = KeepTreePlan.use();
    const submit = async (event: FormEvent) => {
        event.preventDefault();
        setBusy(true);
        const result = await Object.assign(command, { ...plan, treePlanId: Guid.create(), name }).execute();
        setBusy(false);
        setMessage(failure(result));
        if (result.isSuccess) setName('');
    };
    return (
        <form className='bar' onSubmit={event => void submit(event)}>
            <div className='field'><label htmlFor='plan-name'>Name of the plan</label><input id='plan-name' className='plain' required maxLength={80} value={name} onChange={event => setName(event.target.value)} /></div>
            <Button type='submit' label='Keep this plan' disabled={busy || disabled} />
            {message && <p role='alert' className='bad'>{message}</p>}
        </form>
    );
};
