import { formatAmount, plural } from '../../Ui/format';

/** How many hours of trade are on offer, in words. */
export const hoursOfTrade = (hours: number) => {
    if (hours <= 0) return 'none';
    if (hours < 1) return 'under an hour';
    return hours < 48 ? `about ${plural(Math.round(hours), 'hour')}` : `about ${plural(Math.round(hours / 24), 'day')}`;
};

/** What was paid for one item. Below one it reads the other way round, as nobody pays a third of an orb. */
export const rateText = (rate: number) => rate >= 1 ? `${formatAmount(rate)} each` : `1 per ${formatAmount(1 / rate)}`;
