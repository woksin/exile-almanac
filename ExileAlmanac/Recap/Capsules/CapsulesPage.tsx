import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { MyCharacters } from '../../Journal/Characters/Listing/Listing';
import type { Money } from '../../Market/units';
import { useMarket } from '../../Market/useMarket';
import { failure } from '../../Ui/failure';
import { formatAmount, formatDate, formatDuration, formatWhole, plural } from '../../Ui/format';
import { Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { CapsuleKey } from './CapsuleKey';
import { describeLock, formatQuote } from './capsuleText';
import { type Moment, MyCapsules, type TimeCapsule } from './Listing/Listing';
import { OpenCapsule } from './Opening/Opening';
import { SealForm } from './SealForm';

const daysBetween = (from: Date, to: Date) => Math.round((new Date(to).getTime() - new Date(from).getTime()) / 86400000);

const Compared = ({ capsule, money }: { capsule: TimeCapsule; money: Money }) => {
    const { then, now, lock } = capsule;
    const unknown = 'not known';
    const row = (label: string, pick: (moment: Moment) => number, format: (value: number) => string, zero = unknown) => ({ label, known: pick(then) > 0 || pick(now) > 0, then: pick(then) > 0 ? format(pick(then)) : zero, now: pick(now) > 0 ? format(pick(now)) : zero });
    const sameCharacter = then.character === now.character;
    const rows = [
        lock.key === CapsuleKey.price && row(lock.itemName, moment => moment.price, value => formatQuote(lock.itemId, value, money)),
        sameCharacter && row(`${now.character}, level`, moment => moment.level, formatWhole),
        row('Time played', moment => moment.playedSeconds, formatDuration, '0'),
        row('Maps', moment => moment.maps, formatWhole, '0'),
        row('Deaths', moment => moment.deaths, formatWhole, '0'),
        row('A Divine Orb', moment => moment.divineInExalted, value => `${formatAmount(value)} ex`),
        row('The vault, when last counted', moment => moment.vaultDivine, money.format)
    ].filter(entry => entry !== false && entry.known) as ReturnType<typeof row>[];
    return (
        <div className='table-scroll'><table className='ledger' style={{ maxWidth: '44rem' }}>
            <thead><tr><td /><th scope='col' className='r'>Then, {formatDate(then.at)}</th><th scope='col' className='r'>When opened, {formatDate(now.at)}</th></tr></thead>
            <tbody>
                {!sameCharacter && <tr><td>Last played</td><td className='r'>{then.character ? `${then.character}, level ${then.level || unknown}` : unknown}</td><td className='r'>{`${now.character}, level ${now.level || unknown}`}</td></tr>}
                {rows.map(entry => <tr key={entry.label}><td>{entry.label}</td><td className='r'>{entry.then}</td><td className='r'><strong>{entry.now}</strong></td></tr>)}
            </tbody>
        </table></div>
    );
};

const Opened = ({ capsule, money }: { capsule: TimeCapsule; money: Money }) => (
    <li className='offer'>
        <blockquote style={{ margin: 0, fontFamily: 'var(--display)', fontSize: '1.5rem', lineHeight: 1.3, whiteSpace: 'pre-wrap', overflowWrap: 'anywhere', maxWidth: '50ch' }}>{capsule.note}</blockquote>
        <p className='quiet' style={{ margin: '0.5rem 0 0.8rem' }}>
            Sealed {formatDate(capsule.sealedAt)}, to open {describeLock(capsule.lock, money)}.{capsule.readyAt && capsule.lock.key !== CapsuleKey.date && ` That happened on ${formatDate(capsule.readyAt)}, after ${plural(daysBetween(capsule.sealedAt, capsule.readyAt), 'day')}.`}
        </p>
        <Compared capsule={capsule} money={money} />
    </li>
);

const Waiting = ({ capsule, money }: { capsule: TimeCapsule; money: Money }) => {
    const [command] = OpenCapsule.use();
    const [problem, setProblem] = useState('');
    const open = async () => setProblem(failure(await Object.assign(command, { capsuleId: capsule.id }).execute()));
    const { lock, now } = capsule;
    const progress = lock.key === CapsuleKey.level && now.level > 0 ? `Level ${now.level} now.` : lock.key === CapsuleKey.price && now.price > 0 ? `${formatQuote(lock.itemId, now.price, money)} now.` : '';
    return (
        <li className='offer'><div className='offer-line'>
            <h3>{capsule.readyAt ? 'Ready to open' : `Opens ${describeLock(lock, money)}`}</h3>
            <p className='quiet'>Sealed {formatDate(capsule.sealedAt)}. {capsule.readyAt ? `It waited to open ${describeLock(lock, money)}.` : progress}</p>
            {capsule.readyAt && <Button label='Open it' aria-label={`Open the capsule sealed ${formatDate(capsule.sealedAt)}`} onClick={() => void open()} />}
        </div>{problem && <p role='alert' className='bad'>{problem}</p>}</li>
    );
};

export const CapsulesPage = () => {
    const [capsules] = MyCapsules.use();
    const [characters] = MyCharacters.use();
    const { league, prices, money } = useMarket();
    return (
        <Page title='Time capsules' lead='Write to your later self. A capsule stays sealed until its day, level or price comes, and then shows how things were beside how they are.'>
            <QueryView result={capsules} empty={<Notice title='No capsules yet'>Write a note or a prediction below, and choose what opens it.</Notice>}>
                {all => {
                    const closed = all.filter(capsule => !capsule.openedAt);
                    const opened = all.filter(capsule => capsule.openedAt);
                    return (
                        <>
                            {closed.length > 0 && <Section title='Sealed'><ul className='offers'>{closed.map(capsule => <Waiting key={String(capsule.id)} capsule={capsule} money={money} />)}</ul></Section>}
                            {opened.length > 0 && <Section title='Opened'><ul className='offers'>{opened.map(capsule => <Opened key={String(capsule.id)} capsule={capsule} money={money} />)}</ul></Section>}
                        </>
                    );
                }}
            </QueryView>
            <Section title='Seal a new one' note='You cannot read or change it here once it is sealed. The file you can download under Keeping does hold it.'>
                <SealForm league={league} prices={prices.data?.length > 0 ? prices.data : []} money={money} characters={characters.data?.length > 0 ? characters.data : []} />
            </Section>
        </Page>
    );
};
