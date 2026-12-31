import { formatDateTime } from '../../Ui/format';
import type { Money } from '../../Market/units';
import type { WorthPoint } from './Listing/Listing';

const width = 1000;
const height = 230;
const left = 74;
const shown = 24;

/**
 * Each count as a pair of bars that start where the previous count ended: first what the items did, then what the
 * prices did. The second one ends at the new worth.
 */
export const WorthBridge = ({ history, money }: { history: WorthPoint[]; money: Money }) => {
    const points = history.slice(-shown);
    if (points.length < 2) return <p className='quiet'>Count the vault a second time to see what changed and why.</p>;
    const steps = points.slice(1).map((point, index) => {
        const start = points[index].divine;
        return { point, start, between: start + point.fromItems, end: point.divine };
    });
    const levels = steps.flatMap(step => [step.start, step.between, step.end]);
    const high = Math.max(...levels);
    const low = Math.min(...levels);
    const pad = (high - low || high || 1) * 0.08;
    const base = height - 26;
    const y = (value: number) => base - ((value - low + pad) / (high - low + 2 * pad)) * (base - 8);
    const slot = (width - left) / steps.length;
    const bar = Math.min(30, slot * 0.36);
    const rect = (x: number, from: number, to: number, fill: string, title: string) => (
        <rect x={x} y={Math.min(y(from), y(to))} width={bar} height={Math.max(1.5, Math.abs(y(from) - y(to)))} fill={fill}><title>{title}</title></rect>
    );
    const signed = (value: number) => `${value > 0 ? '+' : ''}${money.format(value)}`;
    return (
        <>
            <div className='legend' style={{ marginBottom: '0.6rem' }}>
                <span className='kind' style={{ '--kind': 'var(--brass)' } as React.CSSProperties}>Items gained or spent</span>
                <span className='kind' style={{ '--kind': 'var(--verdigris)' } as React.CSSProperties}>Prices moving</span>
            </div>
            <svg className='chart' viewBox={`0 0 ${width} ${height}`} role='img' aria-label={`What changed the vault over the last ${steps.length} counts`}>
                {[low, (low + high) / 2, high].map((value, index) => (
                    <g key={index}><line x1={left} x2={width} y1={y(value)} y2={y(value)} stroke='var(--rule)' /><text x={left - 8} y={y(value) + 4} fontSize={12} textAnchor='end'>{money.format(value)}</text></g>
                ))}
                {steps.map(({ point, start, between, end }, index) => {
                    const x = left + slot * index + slot / 2 - bar;
                    const when = formatDateTime(point.at);
                    return (
                        <g key={index}>
                            {rect(x, start, between, 'var(--brass)', `${when}: items ${signed(point.fromItems)}`)}
                            {rect(x + bar, between, end, 'var(--verdigris)', `${when}: prices ${signed(point.fromPrices)}`)}
                            {(steps.length <= 7 || index === 0 || index === steps.length - 1) && <text x={x + bar} y={height - 6} fontSize={12} textAnchor='middle'>{when}</text>}
                        </g>
                    );
                })}
            </svg>
        </>
    );
};
