import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { failure } from '../Ui/failure';
import { SaveBuild } from './Saving/Saving';

export const SaveForm = ({ character }: { character: string }) => {
    const [code, setCode] = useState('');
    const [note, setNote] = useState('');
    const [from, setFrom] = useState('');
    const [message, setMessage] = useState('');
    const [busy, setBusy] = useState(false);
    const [command] = SaveBuild.use();
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        setBusy(true);
        const result = await Object.assign(command, { buildVersionId: Guid.create(), character, code, note, usedFrom: from ? new Date(from) : undefined }).execute();
        setBusy(false);
        setMessage(failure(result));
        if (result.isSuccess) { setCode(''); setNote(''); setFrom(''); }
    };
    return (
        <form onSubmit={event => void submit(event)} style={{ display: 'grid', gap: '0.9rem' }}>
            <div className='field'>
                <label htmlFor='build-code'>Code from Path of Building</label>
                <textarea id='build-code' className='plain' rows={4} required value={code} aria-describedby='build-code-help' onChange={event => setCode(event.target.value)} spellCheck={false} />
                <p id='build-code-help' className='quiet'>In Path of Building for Path of Exile 2, open Import/Export Build, press Generate, then Copy. Paste the code itself, not a link.</p>
            </div>
            <div className='bar' style={{ marginBottom: 0 }}>
                <div className='field' style={{ flex: '1 1 16rem' }}><label htmlFor='build-note'>What you changed and why (optional)</label><input id='build-note' className='plain' maxLength={500} value={note} onChange={event => setNote(event.target.value)} /></div>
                <div className='field'><label htmlFor='build-from'>Played like this since (empty means now)</label><input id='build-from' className='plain' type='datetime-local' value={from} onChange={event => setFrom(event.target.value)} /></div>
            </div>
            <div><Button type='submit' label='Save this version' disabled={busy} /></div>
            {message && <p role='alert' className='bad'>{message}</p>}
        </form>
    );
};
