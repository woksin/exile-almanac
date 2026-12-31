import { formatAmount } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { PatternsInDeaths } from './Patterns/Patterns';
import type { DeathCondition } from './Patterns/Patterns';
import { RateDifference } from './Patterns/RateDifference';

const differences: Record<RateDifference, { text: string; tone: string }> = {
    [RateDifference.unknown]: { text: 'too little time to say', tone: 'quiet' },
    [RateDifference.notClear]: { text: 'no clear difference', tone: 'quiet' },
    [RateDifference.moreOften]: { text: 'more often', tone: 'bad' },
    [RateDifference.lessOften]: { text: 'less often', tone: 'good' }
};

const hours = (value: number) => value < 1 ? `${Math.round(value * 60)} min` : `${formatAmount(value)} h`;
const rate = (condition: DeathCondition) => condition.difference === RateDifference.unknown ? '' : formatAmount(condition.deaths / condition.hours);

/** Death rates per hour played under each condition, for the questions with enough deaths to answer. */
export const PatternSection = () => {
    const [patterns] = PatternsInDeaths.use();
    const all = patterns.data ?? [];
    if (all.length === 0) return null;
    const shown = all.filter(pattern => pattern.enoughData);
    const hidden = all.filter(pattern => !pattern.enoughData);
    return (
        <Section title='Patterns' note='Deaths per hour played that way, towns and hideouts left out.'>
            {shown.length > 0 && (
                <div className='columns' style={{ rowGap: '1.5rem' }}>
                    {shown.map(pattern => (
                        <div key={pattern.id} style={{ minWidth: 0 }}>
                            <h3 style={{ fontSize: '1.2rem' }}>{pattern.title}</h3>
                            <div className='table-scroll'><table className='ledger'>
                                <thead><tr><th><span className='sr-only'>Condition</span></th><th className='r'>Deaths</th><th className='r'>Played</th><th className='r'>Per hour</th><th>Against the rest</th></tr></thead>
                                <tbody>{pattern.conditions.map(condition => (
                                    <tr key={condition.name}>
                                        <td>{condition.name}</td>
                                        <td className='r'>{condition.deaths}</td>
                                        <td className='r'>{hours(condition.hours)}</td>
                                        <td className='r'>{rate(condition)}</td>
                                        <td className={differences[condition.difference].tone}>{differences[condition.difference].text}</td>
                                    </tr>
                                ))}</tbody>
                            </table></div>
                        </div>
                    ))}
                </div>
            )}
            {hidden.length > 0 && <p className='quiet' style={{ marginTop: '0.8rem' }}>Too few deaths, or too little to compare with, for: {hidden.map(pattern => pattern.title.toLowerCase()).join(', ')}. A pattern needs at least 10 deaths, and an area 5 of its own.</p>}
            <p className='quiet' style={{ marginTop: '0.8rem', maxWidth: '75ch' }}>More or less often is only said when chance alone would rarely give such a gap. It tells you when you die, not why: harder areas and later hours often come together. Time counts for up to an hour after the last thing the log said, so a game left running does not look safe.</p>
        </Section>
    );
};
