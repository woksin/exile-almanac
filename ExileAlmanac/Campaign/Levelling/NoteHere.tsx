import { NoteOnThisArea } from './Notes/Notes';

/** What the player once wrote about the area any character of theirs is in now. */
export const NoteHere = () => {
    const [notes] = NoteOnThisArea.use();
    const note = notes.data?.[0];
    return note ? <p className='area-note'><span className='sr-only'>Your note on this area: </span>{note.text}</p> : null;
};
