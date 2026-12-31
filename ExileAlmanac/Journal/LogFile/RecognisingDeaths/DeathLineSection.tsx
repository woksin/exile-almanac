import { useId, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { failure } from '../../../Ui/failure';
import { formatDateTime, plural } from '../../../Ui/format';
import { Section } from '../../../Ui/Page';
import { RecogniseDeathLine, TakeBackDeathLine, type DeathLineCandidate } from './RecognisingDeaths';

export const DeathLineSection = ({ wording, candidates }: { wording?: string; candidates: DeathLineCandidate[] }) => {
    const id = useId();
    const [choice, setChoice] = useState<string>();
    const [skipped, setSkipped] = useState(false);
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState('');
    const [recognise] = RecogniseDeathLine.use();
    const [takeBack] = TakeBackDeathLine.use();
    const save = async () => {
        setBusy(true);
        setMessage('');
        try {
            const result = wording ? await takeBack.execute() : await Object.assign(recognise, { wording: choice }).execute();
            setMessage(failure(result));
            if (result.isSuccess) setChoice(undefined);
        } catch {
            setMessage('That could not be saved. Try again.');
        } finally {
            setBusy(false);
        }
    };
    return (
        <Section title='Death lines' note='English death lines are read automatically. For another wording, teach the almanac from lines in your log.'>
            {wording ? <>
                <p>Reading <q style={{ overflowWrap: 'anywhere' }}>Name{wording}</q> as a death.</p>
                <Button label='Take back death line' variant='outline' loading={busy} onClick={() => void save()} />
                <p className='quiet'>This also removes deaths read using that wording.</p>
            </> : skipped ? <>
                <p>No death line was chosen.</p>
                <Button label='Show lines again' variant='outline' onClick={() => setSkipped(false)} />
            </> : candidates.length > 0 ? <form onSubmit={event => { event.preventDefault(); if (choice) void save(); }}>
                <fieldset className='field' disabled={busy} style={{ minWidth: 0 }}>
                    <legend>Which of these means you died?</legend>
                    {candidates.map(candidate => (
                        <label key={candidate.wording} style={{ overflowWrap: 'anywhere' }}>
                            <input type='radio' name={id} checked={choice === candidate.wording} onChange={() => setChoice(candidate.wording)} />{' '}
                            <q>Name{candidate.wording}</q> <span className='quiet'>({plural(candidate.count, 'time')}. Last seen {formatDateTime(candidate.lastAt)}{candidate.lastArea ? ` in ${candidate.lastArea}` : ''}.)</span>
                        </label>
                    ))}
                </fieldset>
                <div className='page-actions'>
                    <Button label='Use this death line' type='submit' loading={busy} disabled={!candidates.some(candidate => candidate.wording === choice)} />
                    <Button label='None of these' type='button' variant='outline' disabled={busy} onClick={() => { setSkipped(true); setChoice(undefined); setMessage(''); }} />
                </div>
            </form> : <p className='quiet'>Claim your characters above. If the log has repeated game lines about them, they will appear here.</p>}
            {message && <p role='alert' className='bad'>{message}</p>}
        </Section>
    );
};
