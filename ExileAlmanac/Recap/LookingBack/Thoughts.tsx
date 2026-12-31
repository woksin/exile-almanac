import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { formatDate } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { ChooseSomethingToTry } from './Choosing/Choosing';
import type { MeasuredPlay } from './Comparing/Comparing';
import { AllThoughts } from './Listing/AllThoughts';
import type { Thought } from './Listing/Thought';

const longestTry = 300;

const TryForm = ({ thought, onDone }: { thought: Thought; onDone: (message: string) => void }) => {
    const id = `try-${String(thought.id)}`;
    const [text, setText] = useState(thought.text.slice(0, longestTry));
    const [message, setMessage] = useState('');
    const [choose] = ChooseSomethingToTry.use();
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(choose, { tryId: Guid.create(), about: thought.about, text }).execute();
        setMessage(failure(result));
        if (result.isSuccess) onDone('Started. It is listed under What you tried.');
    };
    return (
        <form onSubmit={event => void submit(event)} style={{ maxWidth: '45rem', marginTop: '0.6rem' }}>
            <div className='field' style={{ marginBottom: '0.6rem' }}>
                <label htmlFor={id}>What do you want to try?</label>
                <textarea id={id} className='plain' rows={2} required autoFocus maxLength={longestTry} value={text} onChange={event => setText(event.target.value)} />
            </div>
            <div className='bar'>
                <Button type='submit' label='Start trying' />
                <Button type='button' label='Cancel' onClick={() => onDone('')} />
            </div>
            <p role='alert' className='bad'>{message}</p>
        </form>
    );
};

const ThoughtRow = ({ thought, title }: { thought: Thought; title: string }) => {
    const [trying, setTrying] = useState(false);
    const [message, setMessage] = useState('');
    return (
        <li style={{ marginBottom: '1.1rem' }}>
            <p className='quiet'>{formatDate(thought.writtenAt)}, about {title.toLowerCase()}</p>
            <p style={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere', maxWidth: '65ch' }}>{thought.text}</p>
            {trying
                ? <TryForm thought={thought} onDone={said => { setTrying(false); setMessage(said); }} />
                : <Button label='Turn into something to try' onClick={() => { setTrying(true); setMessage(''); }} />}
            <p role='status' className='quiet'>{message}</p>
        </li>
    );
};

/** What the player answered earlier, newest first. */
export const Thoughts = ({ measures }: { measures: MeasuredPlay[] }) => {
    const [thoughts] = AllThoughts.use();
    if (!thoughts.data?.length) return null;
    return (
        <Section title='What you wrote down'>
            <ul className='facts'>{thoughts.data.map(thought => (
                <ThoughtRow key={String(thought.id)} thought={thought} title={measures.find(one => one.measure === thought.about)?.title ?? 'your play'} />
            ))}</ul>
        </Section>
    );
};
