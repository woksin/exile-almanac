import { Guid } from '@cratis/fundamentals';
import { KindLabel } from '../../Ui/KindLabel';
import { Section } from '../../Ui/Page';
import { plural } from '../../Ui/format';
import { NewBestsInSession } from './InSession/InSession';
import { formatClock } from './times';

/** The areas that went faster than ever before in one session. Says nothing when there were none. */
export const SessionBests = ({ sessionId }: { sessionId: Guid }) => {
    const [bests] = NewBestsInSession.use({ sessionId });
    const rows = bests.data ?? [];
    if (rows.length === 0) return null;
    return (
        <Section title='Your fastest so far' note='Deaths and areas left within a minute are not counted.'>
            <ul className='plain-list facts'>
                {rows.map(best => (
                    <li key={best.id}>
                        <KindLabel kind={best.kind}>{best.areaName}</KindLabel> in {formatClock(best.seconds)}. <span className='quiet'>Before this session {formatClock(best.earlierSeconds)}, over {plural(best.earlierTimes, 'time')}.</span>
                    </li>
                ))}
            </ul>
        </Section>
    );
};
