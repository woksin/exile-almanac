import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { Section } from '../../Ui/Page';
import type { LookBack, MeasuredPlay } from './Comparing/Comparing';
import { formatMeasure, formatRange, headline } from './measureText';
import { RecordList } from './RecordList';
import { WriteThoughtDown } from './WritingDown/WritingDown';

const Answer = ({ measured }: { measured: MeasuredPlay }) => {
    const [text, setText] = useState('');
    const [message, setMessage] = useState('');
    const [failed, setFailed] = useState(false);
    const [write] = WriteThoughtDown.use();
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(write, { thoughtId: Guid.create(), about: measured.measure, text }).execute();
        setFailed(!result.isSuccess);
        setMessage(result.isSuccess ? 'Written down. You can turn it into something to try below.' : failure(result));
        if (result.isSuccess) setText('');
    };
    return (
        <form onSubmit={event => void submit(event)} style={{ maxWidth: '45rem', marginTop: '1.25rem' }}>
            <div className='field' style={{ marginBottom: '0.7rem' }}>
                <label htmlFor='look-back-answer' style={{ fontSize: '1.15rem', color: 'var(--chalk)' }}>{measured.question}</label>
                <textarea id='look-back-answer' className='plain' rows={3} required maxLength={1000} value={text} onChange={event => setText(event.target.value)} />
            </div>
            <Button type='submit' label='Write it down' />
            <p role={failed ? 'alert' : 'status'} className={failed ? 'bad' : 'quiet'}>{message}</p>
        </form>
    );
};

/** The one number outside the player's usual range, what is behind it, and a question. */
export const StandingOut = ({ look, measured }: { look: LookBack; measured: MeasuredPlay }) => (
    <Section title={headline(measured)}>
        <p style={{ maxWidth: '65ch' }}>
            Recently {formatMeasure(measured.measure, measured.recent ?? 0)}. Your usual range is {formatRange(measured.measure, measured.usualLow ?? 0, measured.usualHigh ?? 0)}.
        </p>
        <p className='quiet' style={{ maxWidth: '65ch' }}>{measured.definition}</p>
        <Answer key={measured.measure} measured={measured} />
        <RecordList key={`${measured.measure}-${look.id}`} measure={measured.measure} records={look.records} />
    </Section>
);
