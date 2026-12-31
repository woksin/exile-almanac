import { formatChance, formatWhole } from '../../Ui/format';
import type { ChanceBar } from './WorkingOut/WorkingOut';

const height = 100;
const mostLabels = 5;

const rangeOf = (bar: ChanceBar) => bar.from === bar.to ? formatWhole(bar.from) : `${formatWhole(bar.from)} to ${formatWhole(bar.to)}`;
const has = (bar: ChanceBar, count?: number) => count !== undefined && bar.from <= count && bar.to >= count;

/** How likely each number of successes is: one bar per number, or per range when there are many. */
export const OutcomeChart = ({ bars, wanted, got }: { bars: ChanceBar[]; wanted: number; got?: number }) => {
    const highest = Math.max(...bars.map(bar => bar.chance));
    const likeliest = bars.find(bar => bar.chance === highest) ?? bars[0];
    const every = Math.ceil(bars.length / mostLabels);
    const gotIsDrawn = bars.some(bar => has(bar, got));
    return (
        <>
            <figure className='outcomes'>
                {/* The bars stretch with the page; the numbers under them are text of the page, so they stay readable on a phone. */}
                <svg viewBox={`0 0 ${bars.length} ${height}`} preserveAspectRatio='none' role='img' aria-label={`How likely each number is. The likeliest is ${rangeOf(likeliest)}, at ${formatChance(highest)}.`}>
                    {bars.map((bar, index) => {
                        const tall = Math.max(0.6, height * bar.chance / highest);
                        return <rect key={bar.from} x={index + 0.06} width={0.88} y={height - tall} height={tall} className={has(bar, got) ? 'got' : bar.from >= wanted ? 'enough' : undefined}><title>{`${rangeOf(bar)}: ${formatChance(bar.chance)}`}</title></rect>;
                    })}
                </svg>
                <div className='outcome-labels' aria-hidden='true'>
                    {bars.map((bar, index) => index % every === 0 && <span key={bar.from} style={{ left: `${100 * (index + 0.5) / bars.length}%` }}>{formatWhole(bar.from)}</span>)}
                </div>
            </figure>
            <p className='quiet'>
                Along the bottom is how many you may get{bars.some(bar => bar.from !== bar.to) && ', several numbers to a bar'}. The tallest bar is {formatChance(highest)}. Green is what you want or more.
                {gotIsDrawn && ' Amber is what you got.'}
                {got !== undefined && !gotIsDrawn && ' What you got is so unlikely here that it has no bar.'}
            </p>
            <details>
                <summary>The bars as numbers</summary>
                <div className='table-scroll'><table className='ledger'>
                    <thead><tr><th>You get</th><th className='r'>Chance</th></tr></thead>
                    <tbody>{bars.map(bar => <tr key={bar.from}><td>{rangeOf(bar)}</td><td className='r'>{formatChance(bar.chance)}</td></tr>)}</tbody>
                </table></div>
            </details>
        </>
    );
};
