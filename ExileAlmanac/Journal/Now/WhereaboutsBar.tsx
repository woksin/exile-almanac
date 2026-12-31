import { Link } from 'react-router-dom';
import { NoteHere } from '../../Campaign/Levelling/NoteHere';
import { CurrentShownPlay } from '../../Demo/Showing/Showing';
import { kindStyle } from '../../Ui/areaKinds';
import { formatDateTime, formatDuration, plural } from '../../Ui/format';
import { useNow } from '../../Ui/useNow';
import { CurrentWhereabouts } from './Now';

export const WhereaboutsBar = () => {
    const [result] = CurrentWhereabouts.use();
    const [shown] = CurrentShownPlay.use();
    const now = useNow();
    const here = result.data?.[0];
    if (!here && shown.data?.invented) return null;
    if (!here) {
        return <div className='whereabouts'>{!result.isPerforming && <span>Nothing recorded yet. <Link to='/log'>Point the almanac at your game log</Link></span>}</div>;
    }

    const session = `/sessions/${here.id}`;
    if (!here.ongoing) {
        return (
            <div className='whereabouts'>
                <span>Last seen in <strong>{here.areaName}</strong>, {formatDateTime(here.enteredAt)}</span>
                <Link to={session}>Open that session</Link>
            </div>
        );
    }

    const since = (from: Date) => formatDuration((now - new Date(from).getTime()) / 1000);
    return (
        <div className='whereabouts'>
            <span className='live' style={kindStyle(here.kind)}><strong>{here.areaName}</strong>, level {here.areaLevel}, for {since(here.enteredAt)}</span>
            {here.character && <span>{here.character}{here.characterLevel > 0 && `, level ${here.characterLevel}`}</span>}
            <Link to={session}>Session {since(here.sessionStartedAt)}</Link>
            <span>{plural(here.areas, 'area')}</span>
            {here.levels > 0 && <span>{plural(here.levels, 'level')} gained</span>}
            {here.deaths > 0 && <span className='bad'>{plural(here.deaths, 'death')}</span>}
            <NoteHere />
        </div>
    );
};
