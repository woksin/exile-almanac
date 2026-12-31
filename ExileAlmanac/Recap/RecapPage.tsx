import { Link } from 'react-router-dom';
import { NothingRecorded } from '../Journal/LogFile/NothingRecorded';
import { WeekDebrief } from '../Journal/Sessions/Debrief/DebriefPanel';
import { useMarket } from '../Market/useMarket';
import type { Money } from '../Market/units';
import { areaKinds } from '../Ui/areaKinds';
import { formatDate, formatDuration, plural } from '../Ui/format';
import { KindLabel } from '../Ui/KindLabel';
import { Page, Section } from '../Ui/Page';
import { QueryView } from '../Ui/QueryView';
import { AllWeeks, type PlayedWeek } from './Weeks/Weeks';

const days = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];

const DayBars = ({ week, longest }: { week: PlayedWeek; longest: number }) => (
    <svg className='chart' viewBox='0 0 420 150' role='img' aria-label={week.days.map((seconds, index) => `${days[index]} ${formatDuration(seconds)}`).join(', ')}>
        {week.days.map((seconds, index) => {
            const size = (seconds / longest) * 100;
            return <g key={index}><title>{`${days[index]}: ${formatDuration(seconds)}`}</title><rect x={index * 60 + 6} y={122 - size} width={42} height={Math.max(seconds > 0 ? 2 : 0, size)} fill='var(--verdigris)' />{seconds > 0 && <text x={index * 60 + 27} y={116 - size} fontSize={12} textAnchor='middle'>{formatDuration(seconds)}</text>}<text x={index * 60 + 27} y={142} fontSize={13} textAnchor='middle'>{days[index]}</text></g>;
        })}
        <line x1={0} x2={420} y1={122} y2={122} stroke='var(--rule-strong)' />
    </svg>
);

const compare = (now: number, before: number | undefined) => {
    if (!before) return '';
    const difference = now - before;
    return Math.abs(difference) < 60 ? ', the same as the week before' : `, ${formatDuration(Math.abs(difference))} ${difference > 0 ? 'more' : 'less'} than the week before`;
};

/** A week that is not over yet cannot be compared with a whole one. */
const isRunning = (week: PlayedWeek) => Date.now() - new Date(week.startsAt).getTime() < 7 * 24 * 3600 * 1000;

const facts = (week: PlayedWeek, money: Money) => [
    week.topLevel > 0 && <>{week.topCharacter} reached level {week.topLevel}{week.levels > 1 && `, with ${week.levels} levels gained in all`}.</>,
    week.maps > 0 && <>{plural(week.maps, 'map')} opened.</>,
    week.deaths > 0 ? <>{plural(week.deaths, 'death')}{week.deadliestArea && `, ${week.deaths > 1 ? 'most of them' : ''} in ${week.deadliestArea}`.replace(',  in', ', in')}.</> : <>Not a single death.</>,
    week.sold > 0 && <>{plural(week.sold, 'item')} sold for {money.format(week.soldDivine)}{week.bestSale && week.sold > 1 && `; the best was ${week.bestSale}`}.</>,
    (week.fromItems !== 0 || week.fromPrices !== 0) && <>Your vault {week.fromItems >= 0 ? 'gained' : 'lost'} {money.format(Math.abs(week.fromItems))} in items{Math.abs(week.fromPrices) > 0.001 && <>, and prices {week.fromPrices > 0 ? 'added' : 'took'} {money.format(Math.abs(week.fromPrices))}</>}.</>,
    week.firstSeen.length > 0 && <>First time in {week.firstSeen.slice(0, 6).join(', ')}{week.firstSeen.length > 6 && ` and ${week.firstSeen.length - 6} more`}.</>
].filter(Boolean);

export const RecapPage = () => {
    const [weeks] = AllWeeks.use();
    const { league, money } = useMarket();
    return (
        <Page title='Weeks' lead='Each week of play, told back to you.'>
            <QueryView result={weeks} empty={<NothingRecorded />}>
                {all => {
                    const longest = Math.max(...all.flatMap(week => week.days), 1);
                    return all.map((week, index) => {
                        const total = week.shares.reduce((sum, share) => sum + share.seconds, 0);
                        const end = new Date(new Date(week.startsAt).getTime() + 6.5 * 86400000);
                        return (
                            <Section key={week.id} title={`${formatDate(week.startsAt)} to ${formatDate(end)}`}>
                                <div className='columns'>
                                    <div>
                                        <p style={{ fontSize: '1.15rem', marginBottom: '0.6rem' }}><strong>{formatDuration(total)}</strong> over {plural(week.sessions, 'session')}{index === 0 && isRunning(week) ? ' so far' : compare(total, all[index + 1]?.shares.reduce((sum, share) => sum + share.seconds, 0))}.</p>
                                        <ul className='facts'>{facts(week, money).map((fact, position) => <li key={position}>{fact}</li>)}</ul>
                                        <p style={{ marginTop: '0.6rem' }}><Link to='/sessions'>See the sessions</Link></p>
                                    </div>
                                    <div>
                                        <DayBars week={week} longest={longest} />
                                        <div className='share-bar' aria-hidden='true'>{week.shares.map(share => <span key={share.kind} style={{ flexGrow: share.seconds, background: areaKinds[share.kind].color }} />)}</div>
                                        <div className='legend'>{week.shares.filter(share => share.seconds > 0).map(share => <KindLabel key={share.kind} kind={share.kind}>{`${areaKinds[share.kind].label} ${Math.round(100 * share.seconds / Math.max(total, 1))}%`}</KindLabel>)}</div>
                                    </div>
                                </div>
                                <WeekDebrief id={week.id} league={league} />
                            </Section>
                        );
                    });
                }}
            </QueryView>
        </Page>
    );
};
