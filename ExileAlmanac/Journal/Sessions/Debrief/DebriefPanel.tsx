import { useEffect, useRef, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { pageAddress } from '../../../Layout/pageAddress';
import { CurrentPriceSource } from '../../../Market/Leagues/Leagues';
import { Notice, QueryView } from '../../../Ui/QueryView';
import { Section } from '../../../Ui/Page';
import { DebriefForSession, DebriefForWeek, type PlayDebrief } from './Debrief';
import {
    asMarkdown, characters, comparison, comparisonNotes, entryFacts, entryTime, moveSize, noPriceMoves, periodName, priceNote, pricePath,
    questions, sessionPath, totals
} from './debriefText';

const DebriefNote = ({ note, week }: { note: PlayDebrief; week: boolean }) => {
    const [message, setMessage] = useState('');
    const source = () => pageAddress(week ? `/weeks#week-${note.id}` : sessionPath(note.id));
    const markdown = () => asMarkdown(note, week, source());
    const copy = async () => {
        try {
            await navigator.clipboard.writeText(markdown());
            setMessage('Copied as Markdown.');
        } catch {
            setMessage('Could not copy. Download the file instead.');
        }
    };
    const download = () => {
        const url = URL.createObjectURL(new Blob([markdown()], { type: 'text/markdown;charset=utf-8' }));
        const link = document.createElement('a');
        link.href = url;
        link.download = `almanac-${periodName(week)}-${note.id}.md`;
        link.click();
        window.setTimeout(() => URL.revokeObjectURL(url), 1000);
    };

    return (
        <div className='prose'>
            <p>{totals(note)} {characters(note)}</p>
            <div className='page-actions'>
                <Button label='Copy as Markdown' onClick={() => void copy()} />
                <Button outlined label='Download .md' onClick={download} />
            </div>
            {message && <p className='quiet' role='status'>{message}</p>}
            <details>
                <summary>What happened</summary>
                <ol className='facts'>
                    {note.entries.map((entry, index) => <li key={`${entry.sessionId}:${entry.at}:${index}`}>
                        {entryTime(entry, week)}: {week ? <Link to={sessionPath(String(entry.sessionId))}>{entry.name}</Link> : entry.name}. {entryFacts(entry)}
                    </li>)}
                </ol>
            </details>
            <h3>What stood out</h3>
            {comparisonNotes(note, week).map(text => <p key={text}>{text}</p>)}
            {note.comparisons.length > 0 && <ul className='facts'>{note.comparisons.map(change => <li key={change.measure}>{comparison(change, week)}</li>)}</ul>}
            <h3>Prices while playing</h3>
            <p>{priceNote(note)}</p>
            {note.priceMoves.length > 0
                ? <ul className='facts'>{note.priceMoves.map(move => <li key={move.itemId}><Link to={pricePath(move.itemId)}>{move.name}</Link>: {moveSize(move)}</li>)}</ul>
                : <p>{noPriceMoves} See <Link to='/worth'>Worth</Link> to count your vault.</p>}
            <h3>Questions to think about</h3>
            <ul className='facts'>{questions(note).map(question => <li key={question}>{question}</li>)}</ul>
        </div>
    );
};

const empty = <Notice title='Nothing to debrief yet' actions={<Link to='/log'>Open Game log</Link>}>Add a game log with recorded play.</Notice>;

export const SessionDebrief = ({ id }: { id: string }) => {
    const [source] = CurrentPriceSource.use();
    const [result] = DebriefForSession.use({ sessionId: Guid.parse(id), league: source.data?.league ?? '' });
    return (
        <Section title='Session debrief' note='Worked out from your records, without AI.'>
            <QueryView result={result} empty={empty}>{([note]) => <DebriefNote note={note} week={false} />}</QueryView>
        </Section>
    );
};

const WeekNote = ({ id, league }: { id: string; league: string }) => {
    const [result] = DebriefForWeek.use({ weekId: id, league });
    return <QueryView result={result} empty={empty}>{([note]) => <DebriefNote note={note} week />}</QueryView>;
};

export const WeekDebrief = ({ id, league }: { id: string; league: string }) => {
    const { hash } = useLocation();
    const anchor = `week-${id}`;
    const linked = hash === `#${anchor}`;
    const [open, setOpen] = useState(linked);
    const details = useRef<HTMLDetailsElement>(null);
    useEffect(() => {
        if (linked) details.current?.scrollIntoView();
    }, [linked]);
    return (
        <details id={anchor} ref={details} open={open} onToggle={event => setOpen(event.currentTarget.open)}>
            <summary>Week debrief</summary>
            {open && <WeekNote id={id} league={league} />}
        </details>
    );
};
