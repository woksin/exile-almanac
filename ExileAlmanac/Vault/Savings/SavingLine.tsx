import { Link } from 'react-router-dom';
import { useMarket } from '../../Market/useMarket';
import { ProgressInLeague } from './Measuring/Measuring';
import { goalName } from './savingText';

/** One quiet line for Today about the goal nearest to done, only when there is one and the vault was counted. */
export const SavingLine = () => {
    const { league, money } = useMarket();
    const [progress] = ProgressInLeague.use({ league });
    const nearest = progress.data?.[0];
    if (!nearest?.saved) return null;
    return (
        <p className='quiet'>
            {nearest.saved.left <= 0 ? `You have enough for ${goalName(nearest.goal)}, at today’s prices` : `${money.format(nearest.saved.left)} left for ${goalName(nearest.goal)}`}. <Link to='/goals'>Saving up</Link>
        </p>
    );
};
