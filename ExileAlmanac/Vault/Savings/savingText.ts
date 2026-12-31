import type { Money } from '../../Market/units';
import { formatDuration, formatWhole, plural } from '../../Ui/format';
import type { Saving } from './Listing/Listing';
import type { SavedSoFar, SavingProgress } from './Measuring/Measuring';

export const goalName = (goal: Saving) => goal.count > 1 ? `${formatWhole(goal.count)} × ${goal.name}` : goal.name;

/** Rounding in sums leaves tiny differences that are not a change. */
export const signed = (money: Money, value: number) => Math.abs(value) < 1e-6 ? 'no change' : `${value > 0 ? '+' : ''}${money.format(value)}`;

export const ago = (at: Date, now: number) => {
    const seconds = Math.max(0, (now - new Date(at).getTime()) / 1000);
    return seconds < 172800 ? formatDuration(seconds) : plural(Math.floor(seconds / 86400), 'day');
};

const whole = (hours: number) => Math.max(1, Math.round(hours));

/** How long is left. Only ever a range, because the pace is one. */
export const timeLeft = (saved: SavedSoFar, pace: SavingProgress['pace']) => {
    if (saved.left <= 0) return 'You have enough, at today’s prices.';
    if (pace.missing > 0) {
        return `Too little to tell how long is left. It takes 3 stretches between counts with at least an hour of play in each, and you have ${pace.stretches}.`;
    }
    if (saved.hoursLow == null) return 'At your recent pace you do not get there: what you hold has not grown between counts.';
    if (saved.hoursHigh == null) return `Roughly ${plural(whole(saved.hoursLow), 'hour')} of play or more. In your slower stretches what you hold did not grow, so there is no upper end.`;
    const [low, high] = [whole(saved.hoursLow), whole(saved.hoursHigh)];
    return low === high ? `Roughly ${plural(low, 'hour')} of play.` : `Roughly ${formatWhole(low)} to ${plural(high, 'hour')} of play.`;
};
