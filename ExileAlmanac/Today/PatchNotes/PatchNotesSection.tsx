import { useId, useSyncExternalStore } from 'react';
import { Button } from '@cratis/components/Common';
import { Link } from 'react-router-dom';
import { plural } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { PatchesToNotice } from './PatchNotes';

const key = 'exile-almanac.patch-notes-dismissed';
const listeners = new Set<() => void>();
const read = () => {
    try { return localStorage.getItem(key) ?? '[]'; }
    catch { return '[]'; }
};
const subscribe = (listener: () => void) => {
    listeners.add(listener);
    window.addEventListener('storage', listener);
    return () => {
        listeners.delete(listener);
        window.removeEventListener('storage', listener);
    };
};
const commitsIn = (value: string): string[] => {
    try { const commits: unknown = JSON.parse(value); return Array.isArray(commits) ? commits.filter(commit => typeof commit === 'string') : []; }
    catch { return []; }
};

export const PatchNotesSection = () => {
    const id = useId();
    const [notes] = PatchesToNotice.use();
    const dismissed = commitsIn(useSyncExternalStore(subscribe, read));
    const newNotes = notes.data?.filter(note => !dismissed.includes(note.commit)) ?? [];
    const dismiss = (commit: string) => {
        const commits = new Set([...commitsIn(read()), commit]);
        localStorage.setItem(key, JSON.stringify([...commits]));
        listeners.forEach(listener => listener());
    };
    if (newNotes.length === 0) return null;
    return (
        <Section title='Passive tree patches'>
            <ul className='plain-list facts'>{newNotes.map(note => (
                <li key={note.commit}>
                    <Link id={`${id}-${note.commit}`} to={`/builds?${new URLSearchParams({ character: note.character, version: String(note.version), patch: note.commit })}`}>
                        Patch {note.name} changed {plural(note.count, 'passive')} you have.
                    </Link>{' '}
                    <Button type='button' size='small' text label='Dismiss' aria-label={`Dismiss the notice for patch ${note.name}`} aria-describedby={`${id}-${note.commit}`}
                        onClick={() => dismiss(note.commit)} />
                </li>
            ))}</ul>
        </Section>
    );
};
