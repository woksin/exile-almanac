import { useId, useRef, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { NoteArea } from './Noting/Noting';
import { RemoveAreaNote } from './Removing/Removing';

interface AreaNoteProps { code: string; name: string; text?: string }

const NoteForm = ({ code, name, text = '', onDone }: AreaNoteProps & { onDone: () => void }) => {
    const id = useId();
    const [draft, setDraft] = useState(text);
    const [message, setMessage] = useState('');
    const [note] = NoteArea.use();
    const [remove] = RemoveAreaNote.use();
    const finish = (result: Parameters<typeof failure>[0]) => {
        setMessage(failure(result));
        if (result.isSuccess) onDone();
    };
    const save = async (event: React.FormEvent) => {
        event.preventDefault();
        finish(await Object.assign(note, { areaCode: code, note: draft }).execute());
    };
    const discard = async () => finish(await Object.assign(remove, { areaCode: code }).execute());
    return (
        <form className='area-note-form' onSubmit={event => void save(event)} onKeyDown={event => { if (event.key === 'Escape') onDone(); }}>
            <div className='field'>
                <label htmlFor={id}>Note on {name}, for every character that comes here</label>
                <textarea id={id} className='plain' rows={3} maxLength={500} autoFocus value={draft} onChange={event => setDraft(event.target.value)} />
            </div>
            <div className='page-actions'>
                <Button type='submit' size='small' label='Save note' disabled={draft.trim().length === 0} />
                {text && <Button type='button' size='small' outlined label='Remove note' onClick={() => void discard()} />}
                <Button type='button' size='small' text label='Cancel' onClick={onDone} />
            </div>
            {message && <p role='alert' className='bad'>{message}</p>}
        </form>
    );
};

/** The player's note on an area, and the way to write one. */
export const AreaNoteEditor = ({ code, name, text }: AreaNoteProps) => {
    const [editing, setEditing] = useState(false);
    const toggle = useRef<HTMLButtonElement>(null);
    const close = () => {
        setEditing(false);
        toggle.current?.focus();
    };
    return (
        <div className='area-note-editor'>
            {text && <p className='area-note'><span className='sr-only'>Your note: </span>{text}</p>}
            <button ref={toggle} type='button' className='note-toggle' aria-expanded={editing} aria-label={`${text ? 'Change the' : 'Write a'} note on ${name}`} onClick={() => setEditing(!editing)}>{text ? 'Change note' : 'Write a note'}</button>
            {editing && <NoteForm code={code} name={name} text={text} onDone={close} />}
        </div>
    );
};
