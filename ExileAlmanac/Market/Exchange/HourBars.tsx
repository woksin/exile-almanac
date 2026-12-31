import { formatTime } from '../../Ui/format';
import type { TradedHour } from './Trading/Trading';

const startOf = (hour: TradedHour) => new Date(new Date(hour.endedAt).getTime() - 3600000);

/** The value traded in each finished hour, by the clock of this machine. */
export const HourBars = ({ hours, format }: { hours: TradedHour[]; format: (divine: number) => string }) => {
    const most = hours.reduce((best, hour) => hour.divine > best.divine ? hour : best, hours[0]);
    const least = hours.reduce((best, hour) => hour.divine < best.divine ? hour : best, hours[0]);
    const summary = `Most was traded in the hour from ${formatTime(startOf(most))} (${format(most.divine)}), least from ${formatTime(startOf(least))} (${format(least.divine)}).`;
    return (
        <>
            <p style={{ marginBottom: '0.9rem' }}>{summary}</p>
            <div className='hour-bars' role='img' aria-label={`Trade per hour. ${summary}`}>
                {hours.map((hour, index) => (
                    <div key={String(hour.endedAt)} title={`From ${formatTime(startOf(hour))}: ${format(hour.divine)}`}>
                        <div className='track'><span style={{ height: `${most.divine > 0 ? (hour.divine / most.divine) * 100 : 0}%` }} /></div>
                        <span className='hour'>{index % 6 === 0 && formatTime(startOf(hour))}</span>
                    </div>
                ))}
            </div>
        </>
    );
};
