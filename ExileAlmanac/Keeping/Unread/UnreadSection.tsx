import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { Section } from '../../Ui/Page';
import { QueryView } from '../../Ui/QueryView';
import { AllUnreadLines, type UnreadLine } from './Unread';

const reportOf = (lines: UnreadLine[]) => ['Item lines Exile Almanac could not read (times seen, line)', ...lines.map(line => `${line.count} x ${line.text}`)].join('\n');

const Report = ({ lines }: { lines: UnreadLine[] }) => {
    const [said, setSaid] = useState('');
    const report = reportOf(lines);
    const copy = async () => {
        try {
            await navigator.clipboard.writeText(report);
            setSaid('Copied. Nothing was sent anywhere.');
        } catch {
            setSaid('Copying did not work here. Select the text above and copy it.');
        }
    };
    return (
        <>
            <div className='field' style={{ marginBottom: '0.75rem' }}>
                <label htmlFor='unread-report'>Text for a bug report</label>
                <textarea id='unread-report' className='plain' readOnly rows={Math.min(12, lines.length + 1)} value={report} />
            </div>
            <Button label='Copy this text' onClick={() => void copy()} />
            <p className='quiet' role='status'>{said}</p>
        </>
    );
};

/** The item lines the almanac keeps as they are, without knowing what they mean. */
export const UnreadSection = () => {
    const [unread] = AllUnreadLines.use();
    return (
        <Section title='What I could not read' note='Lines on kept items, gear and found waystones. Some are only descriptions. Lines with your character names or item names are left out; read the text before you share it.'>
            <QueryView result={unread} empty={<p className='quiet'>Nothing so far. Keep an item in the Notebook, and any line the almanac cannot read shows up here.</p>}>
                {lines => <Report lines={lines} />}
            </QueryView>
        </Section>
    );
};
