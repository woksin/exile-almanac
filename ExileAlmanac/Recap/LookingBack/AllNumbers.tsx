import { Section } from '../../Ui/Page';
import type { MeasuredPlay } from './Comparing/Comparing';
import { Difference } from './Comparing/Difference';
import { against, amount, formatMeasure, formatRange } from './measureText';

/** Every measure, whether or not it stands out. */
export const AllNumbers = ({ measures }: { measures: MeasuredPlay[] }) => (
    <Section title='All the numbers'>
        <div className='table-scroll'><table className='ledger'>
            <thead><tr><th>Number</th><th>Recently</th><th>Your usual range</th><th>Compared</th></tr></thead>
            <tbody>{measures.map(one => (
                <tr key={one.measure}>
                    <td style={{ minWidth: '16rem' }}><strong>{one.title}</strong><p className='quiet' style={{ maxWidth: '48ch' }}>{one.definition}</p></td>
                    <td>{one.recent == null ? 'nothing to count' : formatMeasure(one.measure, one.recent)}<p className='quiet'>{amount(one.recentAmount, one.countedIn)}</p></td>
                    <td>{one.usualLow == null || one.usualHigh == null ? 'not known yet' : formatRange(one.measure, one.usualLow, one.usualHigh)}<p className='quiet'>{amount(one.earlierAmount, one.countedIn)} in {one.stretches} {one.stretches === 1 ? 'stretch' : 'stretches'}</p></td>
                    <td style={{ minWidth: '13rem' }}>{against(one)}{one.difference === Difference.unknown && <p className='quiet'>Needs {one.needs}.</p>}</td>
                </tr>
            ))}</tbody>
        </table></div>
        <details style={{ marginTop: '1rem', maxWidth: '70ch' }}>
            <summary>How something stands out</summary>
            <p style={{ marginTop: '0.5rem' }}>Your earlier play is cut into stretches of 3 days with play, and each number is worked out for every stretch. The usual range is the middle 80 percent of those: the highest and lowest tenth are left out. A recent number stands out when it lies outside that range. If several do, the page names the one furthest outside for the width of its range.</p>
            <p style={{ marginTop: '0.5rem' }}>The rule is the same for every number and knows only your own play. It cannot tell why a number moved: a new character, harder areas or a patch can all do it. The amounts of play it asks for are the almanac’s own choice.</p>
        </details>
    </Section>
);
