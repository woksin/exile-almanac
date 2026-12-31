import { formatDate } from '../../Ui/format';
import { formatClock } from '../Bests/times';
import type { BossTry } from './Fights/BossTry';

/** One mark per try, oldest first. The table below the marks says the same in words. */
export const TryMarks = ({ name, tries }: { name: string; tries: BossTry[] }) => {
    const longest = Math.max(1, ...tries.map(attempt => attempt.seconds));
    return (
        <figure className='boss-tries'>
            <div className='boss-marks' role='img' aria-label={`${tries.length} tries in ${name} in time order. The table below lists them.`}>
                {tries.map((attempt, index) => (
                    <span key={attempt.id} className={attempt.won ? 'boss-mark won' : 'boss-mark'} title={`Try ${index + 1}, ${formatDate(attempt.startedAt)}: ${formatClock(attempt.seconds)}`}>
                        <span className='length' style={{ height: `calc(${Math.max(0.04, attempt.seconds / longest).toFixed(3)} * (100% - 1.2rem))` }} />
                        <span className='sign'>{attempt.won ? '✓' : attempt.deaths > 0 ? '×' : ''}</span>
                    </span>
                ))}
            </div>
            <figcaption className='quiet'>Oldest first. Taller is longer. × you died, ✓ a win you marked.</figcaption>
        </figure>
    );
};
