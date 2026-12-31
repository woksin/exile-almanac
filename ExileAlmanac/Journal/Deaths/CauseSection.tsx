import { formatDate } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import type { Cause } from './causes';

const some = (values: string[]) => values.length > 3 ? `${values.slice(0, 3).join(', ')} and ${values.length - 3} more` : values.join(', ');

/** The causes the player wrote more than once. */
export const CauseSection = ({ causes }: { causes: Cause[] }) => {
    const repeated = causes.filter(cause => cause.deaths > 1);
    return (
        <Section title='Causes that repeat' note='In your own words.'>
            {repeated.length === 0 ? (
                <p className='quiet'>{causes.length === 0 ? 'Write what killed you on a death above. Causes you write more than once are gathered here.' : 'No cause has come up twice yet. Picking an earlier cause from the list keeps the same thing under one name.'}</p>
            ) : (
                <div className='table-scroll'><table className='ledger'>
                    <thead><tr><th>Cause</th><th className='r'>Deaths</th><th>Where</th><th>Last time</th><th>What you wrote to do</th></tr></thead>
                    <tbody>{repeated.map(cause => (
                        <tr key={cause.name}><td>{cause.name}</td><td className='r'>{cause.deaths}</td><td>{some(cause.areas)}</td><td>{formatDate(cause.latest)}</td><td>{cause.lessons[0]}</td></tr>
                    ))}</tbody>
                </table></div>
            )}
        </Section>
    );
};
