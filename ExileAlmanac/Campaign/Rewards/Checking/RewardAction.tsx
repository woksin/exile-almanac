import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { failure } from '../../../Ui/failure';
import { TakeCampaignReward } from '../Taking/Taking';
import { TakeBackCampaignReward } from '../TakingBack/TakingBack';
import type { RewardRow } from './Checking';
import { RewardState } from './RewardState';

export const RewardAction = ({ character, row }: { character: string; row: RewardRow }) => {
    const [choice, setChoice] = useState('');
    const [message, setMessage] = useState('');
    const [pending, setPending] = useState(false);
    const [take] = TakeCampaignReward.use();
    const [undo] = TakeBackCampaignReward.use();
    const save = async (event: React.FormEvent) => {
        event.preventDefault();
        const fields = { character, rewardId: row.id };
        setPending(true);
        try {
            const result = row.ticked
                ? await Object.assign(undo, fields).execute()
                : await Object.assign(take, { ...fields, choice: choice || undefined }).execute();
            setMessage(failure(result));
        } finally {
            setPending(false);
        }
    };
    if (row.state === RewardState.taken && !row.guessed && !row.ticked) return null;
    const choosing = !row.ticked && row.choices.length > 0;
    const label = row.ticked ? 'Undo tick' : row.guessed ? 'Confirm' : 'Tick';
    return (
        <form onSubmit={event => void save(event)}>
            {choosing && <div className='field'>
                <label htmlFor={`choice-${row.id}`}>Choose for {row.how}</label>
                <select id={`choice-${row.id}`} className='plain' value={choice} required onChange={event => setChoice(event.target.value)}>
                    <option value=''>Choose one</option>
                    {row.choices.map(option => <option key={option}>{option}</option>)}
                </select>
            </div>}
            <Button type='submit' size='small' variant='outline' label={label} aria-label={`${label}: ${row.how}`} disabled={pending} />
            {message && <p role='alert' className='bad'>{message}</p>}
        </form>
    );
};
