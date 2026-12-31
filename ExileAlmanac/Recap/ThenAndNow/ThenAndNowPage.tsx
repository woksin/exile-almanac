import { useState } from 'react';
import { Link } from 'react-router-dom';
import { MarksSection } from '../../Journal/Markers/MarksSection';
import { formatAmount, formatDate } from '../../Ui/format';
import { Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { useLastAnswer } from '../../Ui/useLastAnswer';
import { daySeconds, readLeagueStart } from '../leagueStart';
import { StartChart, valueAt } from './StartChart';
import { StartKind } from './StartKind';
import { StartMeasure } from './StartMeasure';
import { SideBySide, type StartChoice, type StartSide, type TwoStarts } from './ThenAndNow';

// A query without a value is never sent; the server takes this one to mean its own choice.
const usual = 'default';
const hour = 3600;

const shortName = (start: StartChoice) => start.kind === StartKind.character ? start.name : `League ${formatDate(start.startedAt)}`;

const longName = (start: StartChoice) => start.kind === StartKind.character
    ? `Character ${start.name}, first seen ${formatDate(start.startedAt)}`
    : `League from ${formatDate(start.startedAt)}${start.name && `: ${start.name}`}`;

const measures: { measure: StartMeasure; title: string; format: (value: number) => string; say: (value: number) => string; missing: string }[] = [
    { measure: StartMeasure.level, title: 'Level reached', format: formatAmount, say: value => `level ${formatAmount(value)}`, missing: 'no level gained yet' },
    { measure: StartMeasure.maps, title: 'Maps run', format: formatAmount, say: value => `${formatAmount(value)} ${value === 1 ? 'map' : 'maps'}`, missing: 'no figure' },
    { measure: StartMeasure.deaths, title: 'Deaths', format: formatAmount, say: value => `${formatAmount(value)} ${value === 1 ? 'death' : 'deaths'}`, missing: 'no figure' },
    { measure: StartMeasure.campaign, title: 'Campaign finished', format: value => value >= 1 ? 'Yes' : 'No', say: value => value >= 1 ? 'finished' : 'not finished', missing: 'the log does not show' },
    { measure: StartMeasure.worth, title: 'Vault worth in Divine Orbs', format: formatAmount, say: value => `${formatAmount(value)} Divine Orbs`, missing: 'not noted' }
];

const Compared = ({ sides, now, days }: { sides: StartSide[]; now: number; days: boolean }) => {
    const clock = (at: number) => `${formatAmount(at)} ${days ? 'days' : 'hours'}`;
    const names = sides.map(side => shortName(side.start));
    const longest = Math.max(...sides.map(side => side.length));
    const longer = sides.findIndex(side => side.length > now);
    return (
        <>
            {sides.map((side, index) => side.playedSeconds < hour && (
                <p key={index} role='status'>{side.playedSeconds === 0
                    ? `No play is recorded for ${names[index]}.`
                    : `${names[index]} has under an hour of play, so there is little to compare.`}</p>
            ))}
            {now > 0 && <p>Both have reached {clock(now)} in.{longer >= 0 && ` Past that only ${names[longer]} has data. It is drawn faint${longer === 1 ? ': where you were going then' : ''}.`}</p>}
            {measures.map(({ measure, title, format, say, missing }) => {
                const lines = sides.map(side => side.lines.find(line => line.measure === measure)!);
                if (lines.every(line => line.points.length === 0))
                    return <Section key={measure} title={title}><p className='quiet'>Nothing is recorded for this in either start.</p></Section>;

                const [one, other] = lines.map(line => line.atNow ?? undefined);
                const sentence = `At ${clock(now)}: ${lines.map((line, index) => `${line.atNow == null ? missing : say(line.atNow)} for ${names[index]}`).join(', ')}.`
                    + (measure !== StartMeasure.campaign && one !== undefined && other !== undefined ? (format(one) === format(other) ? ' The same.' : ` ${names[one > other ? 0 : 1]} has ${format(Math.abs(one - other))} more.`) : '');
                const finished = measure === StartMeasure.campaign
                    ? lines.map((line, index) => ({ name: names[index], at: line.points.find(point => point.value >= 1)?.at })).filter(found => found.at !== undefined)
                    : [];
                const rows = [...new Set([0, 1, 2, 3, 4, 5, 6, 7, 8].map(part => longest * part / 8).concat(now))].sort((first, second) => first - second);
                return (
                    <Section key={measure} title={title}>
                        {now > 0 && <p>{sentence}</p>}
                        {finished.map(found => <p key={found.name} className='quiet'>{found.name} finished the campaign {clock(found.at!)} in.</p>)}
                        {measure !== StartMeasure.campaign && <StartChart sides={sides.map((side, index) => ({ name: names[index], length: side.length, points: lines[index].points }))}
                            now={now} format={format} clock={clock} label={`${title}: ${names.join(' and ')}`} />}
                        <table className='sr'>
                            <caption>{title}</caption>
                            <thead><tr><th scope='col'>Time in</th>{names.map((name, index) => <th key={index} scope='col'>{name}</th>)}</tr></thead>
                            <tbody>{rows.map(at => (
                                <tr key={at}>
                                    <th scope='row'>{clock(at)}</th>
                                    {sides.map((side, index) => {
                                        const value = at <= side.length ? valueAt(lines[index].points, at) : undefined;
                                        return <td key={index}>{value === undefined ? 'no data' : format(value)}</td>;
                                    })}
                                </tr>
                            ))}</tbody>
                        </table>
                    </Section>
                );
            })}
        </>
    );
};

export const ThenAndNowPage = () => {
    const [first, setFirst] = useState(usual);
    const [second, setSecond] = useState(usual);
    const [clock, setClock] = useState('hours');
    const [result] = SideBySide.use({ first, second, clock, leagueStart: daySeconds(readLeagueStart()) });
    const answer = useLastAnswer<TwoStarts>(result.data?.[0]);
    const choose = (label: string, id: string, value: string, change: (value: string) => void, choices: StartChoice[]) => (
        <div className='field'>
            <label htmlFor={id}>{label}</label>
            <select id={id} className='plain' value={value} onChange={event => change(event.target.value)}>
                {choices.map(choice => <option key={choice.id} value={choice.id}>{longName(choice)}</option>)}
            </select>
        </div>
    );
    return (
        <Page title='Then and now' lead='Two of your own starts at the same number of hours or days in.'>
            <QueryView result={answer ? { ...result, data: [answer] } : result} empty={<Notice title='There is nothing to compare yet'>Choose your game log on the <Link to='/log'>Game log</Link> page, and say which characters are yours.</Notice>}>
                {([told]) => (
                    <>
                        {told.sides.length < 2
                            ? <Notice title='There is only one start so far'>Say that another character is yours, or mark the day a league began below.</Notice>
                            : (
                                <>
                                    <div className='bar'>
                                        {choose('Start', 'then-first', told.sides[0].start.id, setFirst, told.choices)}
                                        {choose('Compared with', 'then-second', told.sides[1].start.id, setSecond, told.choices)}
                                        <div className='field'>
                                            <label htmlFor='then-clock'>Line up on</label>
                                            <select id='then-clock' className='plain' value={clock} onChange={event => setClock(event.target.value)}>
                                                <option value='hours'>Hours played</option>
                                                <option value='days'>Days since the start</option>
                                            </select>
                                        </div>
                                    </div>
                                    <p className='quiet'>Hours played is the fairer clock, because it leaves out the days you did not play.</p>
                                    <Compared sides={told.sides} now={told.now} days={told.id === 'days'} />
                                </>
                            )}
                        <p className='quiet'>A league start is a day you set on <Link to='/league'>Your league</Link>, or a day you marked with the word league. It runs until the next one.</p>
                        <MarksSection />
                    </>
                )}
            </QueryView>
        </Page>
    );
};
