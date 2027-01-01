import { useState, type FormEvent } from 'react';
import { Button } from '@cratis/components/Common';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { failure } from '../../Ui/failure';
import { FollowBuild } from './Following/Following';
import type { FollowedBuild } from './Listing/Listing';
import { RenewFollowedBuild } from './Renewing/Renewing';

export const GuideForm = ({ character, current, renew, done }: { character: string; current?: FollowedBuild; renew?: boolean; done: () => void }) => {
    const [follow] = FollowBuild.use();
    const [renewGuide] = RenewFollowedBuild.use();
    const [confirm] = useConfirmationDialog('Follow another build?', `This will stop following ${current?.name ?? 'the current build'}. Your saved versions will not change.`, DialogButtons.YesNo);
    const [name, setName] = useState('');
    const [note, setNote] = useState('');
    const [code, setCode] = useState('');
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState('');
    const submit = async (event: FormEvent) => {
        event.preventDefault();
        setBusy(true);
        try {
            if (!renew && current && await confirm() !== DialogResult.Yes) return;
            const result = renew && current ? await Object.assign(renewGuide, { character, revision: current.revision, code }).execute()
                : await Object.assign(follow, { character, name, note, code, replaces: current?.revision }).execute();
            setMessage(failure(result));
            if (result.isSuccess) done();
        } finally { setBusy(false); }
    };
    return (
        <form onSubmit={event => void submit(event)} style={{ display: 'grid', gap: '0.9rem' }}>
            {!renew && <>
                <div className='field'><label htmlFor='guide-name'>Guide name</label><input id='guide-name' className='plain' required maxLength={80} value={name} onChange={event => setName(event.target.value)} /></div>
                <div className='field'><label htmlFor='guide-note'>Where it came from (optional)</label><input id='guide-note' className='plain' maxLength={500} value={note} onChange={event => setNote(event.target.value)} /></div>
            </>}
            <div className='field'>
                <label htmlFor='guide-code'>Code from Path of Building</label>
                <textarea id='guide-code' className='plain' rows={4} required value={code} aria-describedby='guide-code-help' onChange={event => setCode(event.target.value)} spellCheck={false} />
                <p id='guide-code-help' className='quiet'>In Path of Building for Path of Exile 2, open Import/Export Build, press Generate, then Copy. Paste the code itself, not a link.</p>
            </div>
            <div><Button type='submit' label={renew ? 'Save the newer code' : 'Follow this build'} disabled={busy} /></div>
            {message && <p role='alert' className='bad'>{message}</p>}
        </form>
    );
};
