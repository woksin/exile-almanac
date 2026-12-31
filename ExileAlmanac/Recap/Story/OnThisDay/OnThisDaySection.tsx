import { formatDate, formatDuration, plural } from '../../../Ui/format';
import { Section } from '../../../Ui/Page';
import { DaysAgo } from './DaysAgo';
import { OnThisDay, type DayBack } from './OnThisDay';

const ago: Record<DaysAgo, string> = { [DaysAgo.unknown]: 'Earlier', [DaysAgo.week]: 'A week ago', [DaysAgo.month]: 'A month ago', [DaysAgo.fourMonths]: 'Four months ago' };

const list = (names: string[]) => names.length <= 3 ? names.join(', ') : `${names.slice(0, 3).join(', ')} and ${names.length - 3} more`;

const tell = (day: DayBack) => [
    day.seconds > 0 && `You played ${formatDuration(day.seconds)}${day.maps > 0 ? `, ran ${plural(day.maps, 'map')}` : ''} and ${day.deaths > 0 ? `died ${plural(day.deaths, 'time')}` : 'did not die once'}.`,
    day.topLevel > 0 && `${day.topCharacter} reached level ${day.topLevel}.`,
    day.firstSeen.length > 0 && `You saw ${list(day.firstSeen)} for the first time.`,
    day.sold.length > 0 && `You sold ${list(day.sold)}.`,
    day.crafted.length > 0 && `You finished a craft: ${list(day.crafted)}.`
].filter(Boolean).join(' ');

/** What happened a week, a month and four months ago. Shows nothing when there is nothing to tell. */
export const OnThisDaySection = () => {
    const [days] = OnThisDay.use();
    if (!(days.data?.length > 0)) return null;
    return (
        <Section title='On this day'>
            <ul className='facts'>{days.data.map(day => <li key={day.id}><strong>{ago[day.id]}</strong>, {formatDate(day.day)}. {tell(day)}</li>)}</ul>
        </Section>
    );
};
