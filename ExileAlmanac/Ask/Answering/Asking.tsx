import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { Section } from '../../Ui/Page';
import { pageAddress } from '../../Layout/pageAddress';
import { Notice } from '../../Ui/QueryView';
import { FindModelInUse } from './ModelInUse';

interface Reply {
    text?: string;
    lookUps?: { name: string; page: string }[];
    stopped?: boolean;
    problem?: string;
}

const examples = [
    'What stood out last week compared with my earlier weeks?',
    'Where do I die most, and how did my latest deaths happen?',
    'Which maps am I slower in than I used to be?',
    'Is what my vault is worth growing from items or from prices?',
    'What did I change in my build or gear lately?',
    'Did my last session go the way I planned it?'
];

const words = (name: string) => (name.charAt(0).toUpperCase() + name.slice(1)).replaceAll('_', ' ');

const NotSetUp = ({ problem }: { problem: string }) => (
    <Notice title={problem ? 'The model’s settings need a look' : 'No model is set up'} failed={problem !== ''}>
        {problem && <>{problem} </>}
        Set <code>Ask__Endpoint</code> and <code>Ask__Model</code> before you start the almanac, then ask here. With Ollama on this machine the address
        is <code>http://localhost:11434/v1</code>, with LM Studio <code>http://localhost:1234/v1</code>. With Docker Compose, set <code>ASK_ENDPOINT</code> and <code>ASK_MODEL</code>,
        and write <code>host.docker.internal</code> instead of <code>localhost</code>. Choose a model that can call tools.
        A key, if yours needs one, goes in <code>Ask__Key</code> or <code>ASK_KEY</code> and is never shown here.
    </Notice>
);

const Answered = ({ question, reply, onNew }: { question: string; reply: Reply; onNew: () => void }) => {
    const [copied, setCopied] = useState('');
    const lookUps = reply.lookUps ?? [];
    const copy = async () => {
        const sources = lookUps.length > 0
            ? `From the almanac: ${lookUps.map(used => `${words(used.name)} ${pageAddress(used.page)}`).join(', ')}`
            : 'Not from the almanac: no query was used.';
        try {
            await navigator.clipboard.writeText(`${question}\n\n${reply.text}\n\n${sources}`);
            setCopied('Copied.');
        } catch {
            setCopied('Could not copy. Select the text instead.');
        }
    };
    return (
        <article aria-label='Answer'>
            <h3>{question}</h3>
            <p className='ask-answer'>{reply.text}</p>
            {lookUps.length > 0 ? (
                <>
                    <h4>Looked up for this answer</h4>
                    <ul className='facts'>
                        {lookUps.map(used => <li key={`${used.name} ${used.page}`}><Link to={used.page}>{words(used.name)}</Link></li>)}
                    </ul>
                    <p className='quiet'>The words are the model’s and can be wrong. The pages above show the figures.</p>
                </>
            ) : <p className='bad'>This answer is not from the almanac. The model looked nothing up.</p>}
            {reply.stopped && <p className='quiet'>The model used all the rounds of queries it may, so there may be more to find.</p>}
            <div className='page-actions'>
                <Button outlined label='Copy' onClick={() => void copy()} />
                <Button label='New question' onClick={onNew} />
                <span className='quiet' role='status'>{copied}</span>
            </div>
        </article>
    );
};

/** Asks the player's own model on the page. The question and answer live here only and are gone when the page is left. */
export const Asking = () => {
    const [model] = FindModelInUse.use();
    const [question, setQuestion] = useState('');
    const [reply, setReply] = useState<Reply>();
    const [message, setMessage] = useState('');
    const [busy, setBusy] = useState(false);
    const asking = useRef<AbortController>(undefined);
    const field = useRef<HTMLTextAreaElement>(null);
    useEffect(() => () => asking.current?.abort(), []);

    const ask = async (event: React.FormEvent) => {
        event.preventDefault();
        const controller = new AbortController();
        asking.current = controller;
        setMessage('');
        setBusy(true);
        try {
            const response = await fetch('/api/ask/answer', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ text: question }),
                signal: controller.signal
            });
            const data = await response.json() as Reply;
            if (response.ok) setReply(data);
            else setMessage(data.problem ?? 'The question could not be answered. Try again.');
        } catch {
            setMessage(controller.signal.aborted ? 'Stopped.' : 'The question could not be answered. Check that the almanac is running, then try again.');
        } finally {
            setBusy(false);
        }
    };
    const pick = (example: string) => {
        setQuestion(example);
        field.current?.focus();
    };
    const startOver = () => {
        setReply(undefined);
        setQuestion('');
        setMessage('');
    };

    if (model.hasExceptions) return <Section title='Ask here'><Notice title='This could not be loaded' failed>Check that the almanac is running, then reload the page.</Notice></Section>;
    if (!model.data?.name) return model.isPerforming ? null : <Section title='Ask here'><NotSetUp problem={model.data?.problem ?? ''} /></Section>;
    return (
        <Section title='Ask here' note={<>Answered by {model.data.name}. {model.data.destination}</>}>
            {reply ? <Answered question={question} reply={reply} onNew={startOver} /> : (
                <form onSubmit={event => void ask(event)}>
                    <div className='field'>
                        <label htmlFor='ask-question'>Your question</label>
                        <textarea id='ask-question' ref={field} className='plain' rows={3} required maxLength={2000} readOnly={busy} value={question} onChange={event => setQuestion(event.target.value)} />
                    </div>
                    <div className='page-actions ask-actions'>
                        {busy
                            ? <Button key='stop' type='button' outlined label='Stop' onClick={() => asking.current?.abort()} />
                            : <Button key='ask' type='submit' label='Ask' disabled={question.trim() === ''} />}
                        <span role='status' className='quiet'>{busy ? 'Looking things up. A model on this machine can take a few minutes.' : ''}</span>
                    </div>
                    {message && <p role='alert' className={message === 'Stopped.' ? 'quiet' : 'bad'}>{message}</p>}
                    {!busy && <>
                        <p className='quiet'>Or start from one of these:</p>
                        <ul className='plain-list ask-examples'>
                            {examples.map(example => <li key={example}><Button type='button' outlined label={example} onClick={() => pick(example)} /></li>)}
                        </ul>
                    </>}
                    <p className='quiet'>Nothing you ask is kept. The question and the answer are gone when you leave this page.</p>
                </form>
            )}
        </Section>
    );
};
