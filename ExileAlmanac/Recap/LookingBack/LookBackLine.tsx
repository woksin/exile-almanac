import { Link } from 'react-router-dom';
import { daySeconds, readLeagueStart } from '../leagueStart';
import { RecentAgainstUsual } from './Comparing/Comparing';
import { headline } from './measureText';

/** One quiet line for Today, only when something stands out. */
export const LookBackLine = () => {
    const [looked] = RecentAgainstUsual.use({ recentSince: 0, leagueStart: daySeconds(readLeagueStart()) });
    const look = looked.data?.[0];
    const chosen = look?.measures.find(one => one.measure === look.standsOut);
    return chosen ? <p className='quiet' style={{ marginTop: '0.75rem' }}>{headline(chosen)}. <Link to='/look-back'>Look back</Link></p> : null;
};
