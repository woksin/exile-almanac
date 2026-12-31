import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { formatWhole, plural } from '../../Ui/format';
import { Section } from '../../Ui/Page';

interface ExportPreview {
    version: number;
    exportedAt: string;
    first: string | null;
    last: string | null;
    complete: boolean;
    kinds: { type: string; count: number; skipped: boolean }[];
    toRestore: number;
}

interface Review {
    preview?: ExportPreview;
    token?: string | null;
    refusal?: string;
    needsNewAlmanac?: boolean;
}

const date = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeStyle: 'short' });
const at = (value: string) => date.format(new Date(value));

export const ReadExport = () => {
    const [review, setReview] = useState<Review>();
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState('');
    const [needsNewAlmanac, setNeedsNewAlmanac] = useState(false);

    const read = async (file: File | undefined) => {
        setReview(undefined);
        setNeedsNewAlmanac(false);
        setMessage('');
        if (!file) return;
        if (file.size > 512 * 1024 * 1024) {
            setMessage('The export is over 512 MiB.');
            return;
        }
        setBusy(true);
        setMessage('Checking the export. Nothing is being restored yet.');
        try {
            const response = await fetch('/api/keeping/review', { method: 'POST', body: file, headers: { 'Content-Type': 'application/x-ndjson' } });
            const data = await response.json() as Review;
            setReview(data);
            setNeedsNewAlmanac(data.needsNewAlmanac === true);
            setMessage(data.refusal ?? '');
        } catch {
            setMessage('The export could not be checked. Nothing was restored.');
        } finally {
            setBusy(false);
        }
    };

    const restore = async (token: string) => {
        setBusy(true);
        setReview(undefined);
        setMessage('Restoring your history.');
        try {
            const response = await fetch('/api/keeping/restore', { method: 'POST', headers: { 'X-Almanac-Review': token } });
            const data = await response.json() as Pick<Review, 'refusal' | 'needsNewAlmanac'> & { restored?: number };
            setNeedsNewAlmanac(data.needsNewAlmanac === true);
            setMessage(data.restored === undefined ? data.refusal ?? 'The restore could not be confirmed.' : `Restored ${plural(data.restored, 'event')}. Your pages may take a moment to catch up.`);
        } catch {
            setMessage('The restore could not be confirmed. Check your almanac before trying again.');
        } finally {
            setBusy(false);
        }
    };

    const preview = review?.preview;
    const token = review?.token;
    return (
        <Section title='Read an export' note='Choose your JSON Lines export to see what is in it. Nothing is written until you press Restore history.'>
            <p style={{ maxWidth: '65ch' }}>Restore keeps what each event was about, its time and its order. Events get new numbers; other recording details are not in the export. Feed prices are skipped. If price collection is on, it fills in its usual month of history. Choose your game log again if you want to follow it on this machine.</p>
            <div className='field'>
                <label htmlFor='keeping-export-file'>Choose an export (up to 512 MiB)</label>
                <input id='keeping-export-file' type='file' accept='.jsonl,application/x-ndjson' disabled={busy} onChange={event => {
                    void read(event.currentTarget.files?.[0]);
                    event.currentTarget.value = '';
                }} />
            </div>
            {preview && <>
                <ul className='facts'>
                    <li>Made {at(preview.exportedAt)}, format version {preview.version}.</li>
                    <li>{preview.complete ? 'The footer confirms the export is complete.' : 'The footer does not confirm a complete export.'}</li>
                    <li>{preview.first && preview.last ? `First date: ${at(preview.first)}. Last date: ${at(preview.last)}.` : 'There are no event dates.'}</li>
                </ul>
                {preview.kinds.length > 0 && <ul className='facts quiet' aria-label='Events by kind'>
                    {preview.kinds.map(kind => <li key={kind.type}>{kind.type}: {formatWhole(kind.count)}{kind.skipped ? ' (skipped)' : ''}</li>)}
                </ul>}
                {!review?.refusal && <p>{preview.toRestore === 0 ? 'There is no player history to restore.' : `${plural(preview.toRestore, 'player event')} will be restored.`}</p>}
                {token && <Button label='Restore history' onClick={() => void restore(token)} />}
            </>}
            <p role='status' className='quiet'>{message} {needsNewAlmanac && <a href='#start-over'>How to start over</a>}</p>
        </Section>
    );
};
