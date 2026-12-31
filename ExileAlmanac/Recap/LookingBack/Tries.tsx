import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { formatDate, plural } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { EndTrying } from './Ending/Ending';
import { AllTries } from './Listing/AllTries';
import type { TryProgress } from './Listing/TryProgress';
import type { TrySide } from './Listing/TrySide';
import { amount, formatMeasure } from './measureText';

const Side = ({ label, side, tried }: { label: string; side: TrySide; tried: TryProgress }) => (
    <div className='figure'>
        <dt>{label}</dt>
        <dd>{side.value == null ? 'Too little yet' : formatMeasure(tried.about, side.value)}</dd>
        <dd className='quiet' style={{ fontSize: '0.95rem' }}>{plural(side.days, 'day')} with play, {amount(side.amount, tried.countedIn)}</dd>
    </div>
);

const Tried = ({ tried }: { tried: TryProgress }) => {
    const [message, setMessage] = useState('');
    const [end] = EndTrying.use();
    const stop = async () => setMessage(failure(await Object.assign(end, { tryId: tried.id }).execute()));
    return (
        <li style={{ marginBottom: '1.5rem' }}>
            <h3 style={{ fontSize: '1.2rem', whiteSpace: 'pre-wrap', overflowWrap: 'anywhere', maxWidth: '55ch' }}>{tried.text}</h3>
            <p className='quiet'>{tried.title}. Started {formatDate(tried.startedAt)}{tried.endedAt ? `, ended ${formatDate(tried.endedAt)}` : ''}.</p>
            <dl className='figures'>
                <Side label='Before' side={tried.before} tried={tried} />
                <Side label={tried.endedAt ? 'While trying' : 'Since'} side={tried.since} tried={tried} />
            </dl>
            {(tried.before.value == null || tried.since.value == null) && <p className='quiet'>Each side needs {tried.needs}.</p>}
            {!tried.endedAt && <Button label='Stop trying this' aria-label={`Stop trying: ${tried.text}`} onClick={() => void stop()} />}
            <p role='alert' className='bad'>{message}</p>
        </li>
    );
};

/** What the player set out to try, with the number it is about before and since. */
export const Tries = () => {
    const [tries] = AllTries.use();
    if (!tries.data?.length) return null;
    return (
        <Section title='What you tried'>
            <p className='quiet' style={{ maxWidth: '65ch', marginBottom: '0.8rem' }}>Before is your last 14 days with play before you started. Since counts sessions begun after that. A change can have many reasons, so this does not show that what you tried caused it.</p>
            <ul className='facts'>{tries.data.map(tried => <Tried key={String(tried.id)} tried={tried} />)}</ul>
        </Section>
    );
};
