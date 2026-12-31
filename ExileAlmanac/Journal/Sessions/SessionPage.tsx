import { Link, useParams } from 'react-router-dom';
import { Guid } from '@cratis/fundamentals';
import { SessionBests } from '../../Atlas/Bests/SessionBests';
import { KindLabel } from '../../Ui/KindLabel';
import { formatDuration, formatLongDate, formatTime, formatWhole } from '../../Ui/format';
import { Figure, Figures, Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { AreaKind } from '../Areas/AreaKind';
import { SessionDebrief } from './Debrief/DebriefPanel';
import { type SessionVisit, VisitsInSession } from './Listing/Listing';
import { VisitStrip } from './VisitStrip';

const isTown = (visit: SessionVisit) => visit.kind === AreaKind.town || visit.kind === AreaKind.hideout;

export const SessionPage = () => {
    const { id = '' } = useParams();
    const [visits] = VisitsInSession.use({ sessionId: Guid.parse(id) });
    const first = visits.data?.[0];
    return (
        <Page title={first ? `${formatLongDate(first.enteredAt)}, ${formatTime(first.enteredAt)}` : 'Session'} actions={<Link to='/sessions'>All sessions</Link>}>
            <QueryView result={visits} empty={<Notice title='This session is not in the almanac' actions={<Link to='/sessions'>See all sessions</Link>}>It may belong to a character you released.</Notice>}>
                {rows => {
                    const total = rows.reduce((sum, visit) => sum + visit.seconds, 0);
                    const town = rows.filter(isTown).reduce((sum, visit) => sum + visit.seconds, 0);
                    const levels = rows.flatMap(visit => visit.levels);
                    return (
                        <>
                            <Figures>
                                <Figure label='Played' value={formatDuration(total)} />
                                <Figure label='In town or hideout' value={formatDuration(town)} />
                                <Figure label='Areas' value={formatWhole(rows.filter(visit => !isTown(visit)).length)} />
                                {levels.length > 0 && <Figure label='Levels' value={`${levels[0].level - 1} to ${levels[levels.length - 1].level}`} />}
                                <Figure label='Deaths' value={formatWhole(rows.reduce((sum, visit) => sum + visit.deaths, 0))} />
                            </Figures>
                            <SessionBests sessionId={Guid.parse(id)} />
                            <SessionDebrief id={id} />
                            <Section title='The run of it' note='Each block is one stay. Its width is time and its height is the area’s level.'>
                                <VisitStrip visits={rows} />
                            </Section>
                            <Section title='Area by area'>
                                <div className='table-scroll'>
                                    <table className='ledger'>
                                        <thead><tr><th>Entered</th><th>Area</th><th className='r'>Area level</th><th className='r'>Stayed</th><th>Character</th><th>What happened</th></tr></thead>
                                        <tbody>
                                            {rows.map((visit, index) => (
                                                <tr key={`${visit.id}:${index}`} id={`visit-${index}`}>
                                                    <td>{formatTime(visit.enteredAt)}</td>
                                                    <td><KindLabel kind={visit.kind}>{visit.areaName}{visit.act > 0 && !isTown(visit) && <span className='quiet'>act {visit.act}</span>}</KindLabel></td>
                                                    <td className='r'>{visit.areaLevel}</td>
                                                    <td className='r'>{formatDuration(visit.seconds)}</td>
                                                    <td className='quiet'>{visit.character}{visit.characterLevel > 0 && ` ${visit.characterLevel}`}</td>
                                                    <td>
                                                        {visit.deaths > 0 && <span className='bad'>{visit.deaths === 1 ? 'Died' : `Died ${visit.deaths} times`}. </span>}
                                                        {visit.levels.length > 0 && <span>Reached level {visit.levels[visit.levels.length - 1].level}. </span>}
                                                        {visit.rewards.map((reward, position) => <span key={position} className='good'>{reward}. </span>)}
                                                    </td>
                                                </tr>
                                            ))}
                                        </tbody>
                                    </table>
                                </div>
                            </Section>
                        </>
                    );
                }}
            </QueryView>
        </Page>
    );
};
