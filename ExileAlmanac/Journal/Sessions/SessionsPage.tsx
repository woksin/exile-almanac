import { Link } from 'react-router-dom';
import { formatDate, formatDuration, formatTime, formatWhole, plural } from '../../Ui/format';
import { Figure, Figures, Page, Section } from '../../Ui/Page';
import { QueryView } from '../../Ui/QueryView';
import { NothingRecorded } from '../LogFile/NothingRecorded';
import { AllSessions, type SessionSummary } from './Listing/Listing';
import { DayChart } from './Ribbons/DayChart';
import { RecentRibbons } from './Ribbons/Ribbons';
import { TimeSplit } from './TimeSplit';

const seconds = (session: SessionSummary) => (new Date(session.endedAt).getTime() - new Date(session.startedAt).getTime()) / 1000;
const sum = (sessions: SessionSummary[], pick: (session: SessionSummary) => number) => sessions.reduce((total, session) => total + pick(session), 0);

export const SessionsPage = () => {
    const [sessions] = AllSessions.use();
    const [ribbons] = RecentRibbons.use({ sessions: 120 });
    return (
        <Page title='Sessions' lead='Every stretch of play the game log knows about. A break of 45 minutes starts a new session.'>
            <QueryView result={sessions} empty={<NothingRecorded />}>
                {rows => (
                    <>
                        <Figures>
                            <Figure label='Sessions' value={formatWhole(rows.length)} />
                            <Figure label='Time played' value={formatWhole(sum(rows, seconds) / 3600)} unit='hours' />
                            <Figure label='Spent in town' value={`${formatWhole(100 * sum(rows, row => row.townSeconds) / Math.max(1, sum(rows, seconds)))}%`} />
                            <Figure label='Maps' value={formatWhole(sum(rows, row => row.maps))} />
                            <Figure label='Deaths' value={formatWhole(sum(rows, row => row.deaths))} />
                        </Figures>
                        <Section title='Day by day' note='One line per day, in the hours you play. Select a session to open it.'>
                            <QueryView result={ribbons} empty={null}>{data => <DayChart ribbons={data} days={31} />}</QueryView>
                        </Section>
                        <Section title='All sessions'>
                            <div className='table-scroll'>
                                <table className='ledger'>
                                    <thead><tr><th>Started</th><th>Character</th><th className='r'>Length</th><th>Where the time went</th><th className='r'>Areas</th><th className='r'>Maps</th><th className='r'>Levels</th><th className='r'>Deaths</th></tr></thead>
                                    <tbody>
                                        {rows.map(session => (
                                            <tr key={String(session.id)}>
                                                <td><Link to={`/sessions/${session.id}`}>{formatDate(session.startedAt)}, {formatTime(session.startedAt)}</Link></td>
                                                <td className={session.characterAssumed ? 'quiet' : undefined} title={session.characterAssumed ? 'The log never names a character in this session. This is the one played before it.' : undefined}>{session.characters.join(', ') || 'Not known'}</td>
                                                <td className='r'>{formatDuration(seconds(session))}</td>
                                                <td style={{ minWidth: '12rem' }}><TimeSplit session={session} /></td>
                                                <td className='r'>{session.areas}</td>
                                                <td className='r'>{session.maps || ''}</td>
                                                <td className='r'>{session.levelsGained ? `+${session.levelsGained}` : ''}</td>
                                                <td className='r bad' aria-label={plural(session.deaths, 'death')}>{session.deaths || ''}</td>
                                            </tr>
                                        ))}
                                    </tbody>
                                </table>
                            </div>
                        </Section>
                    </>
                )}
            </QueryView>
        </Page>
    );
};
