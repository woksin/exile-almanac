import type { Money } from '../../../Market/units';
import { formatAmount, formatDateTime } from '../../../Ui/format';
import { useWidth } from '../../../Ui/useWidth';
import type { CountStretch } from './Reading';

export const HoursChart = ({ stretches, money }: { stretches: CountStretch[]; money: Money }) => {
    const [measure, width] = useWidth<HTMLDivElement>(320);
    const plotted = stretches.flatMap(stretch => stretch.hours != null && stretch.perHour != null
        ? [{ stretch, hours: stretch.hours, rate: stretch.perHour }] : []).reverse();
    const total = plotted.reduce((sum, bar) => sum + bar.hours, 0);
    if (total === 0) return <p className='quiet'>No stretches have enough logged play to draw a rate.</p>;

    const left = 88;
    const height = 200;
    const bottom = height - 24;
    const plotWidth = width - left - 6;
    const high = Math.max(0, ...plotted.map(bar => bar.rate));
    const low = Math.min(0, ...plotted.map(bar => bar.rate));
    const pad = (high - low || 1) * 0.1;
    const x = (hours: number) => left + hours / total * plotWidth;
    const y = (rate: number) => bottom - (rate - low + pad) / (high - low + 2 * pad) * (bottom - 6);
    const edges = plotted.reduce<number[]>((ends, bar) => { ends.push(ends[ends.length - 1] + bar.hours); return ends; }, [0]);
    return (
        <div ref={measure}>
            <svg className='chart' viewBox={`0 0 ${width} ${height}`} role='img' aria-label='Item change per hour and hours played, oldest stretch first. The table lists the same values.'>
                {[...new Set([low, 0, high])].map(rate => (
                    <g key={rate}>
                        <line x1={left} x2={x(total)} y1={y(rate)} y2={y(rate)} stroke={rate === 0 ? 'var(--chalk-2)' : 'var(--rule)'} />
                        <text x={left - 6} y={y(rate) + 4} fontSize={11} textAnchor='end'>{money.format(rate)}/h</text>
                    </g>
                ))}
                {plotted.map(({ stretch, hours, rate }, index) => {
                    const title = `${formatDateTime(stretch.from)} to ${formatDateTime(stretch.to)}: ${formatAmount(hours)} h, ${money.format(rate)}/h`;
                    const start = x(edges[index]);
                    const end = x(edges[index + 1]);
                    return rate === 0
                        ? <line key={stretch.id} x1={start} x2={end} y1={y(0)} y2={y(0)} stroke='var(--brass)' strokeWidth={3}><title>{title}</title></line>
                        : <rect key={stretch.id} x={start} y={Math.min(y(0), y(rate))} width={end - start} height={Math.abs(y(0) - y(rate))} fill='var(--brass)' stroke='var(--ink-0)' strokeWidth={0.75}><title>{title}</title></rect>;
                })}
                <text x={left} y={height - 4} fontSize={11}>0 h</text>
                <text x={x(total)} y={height - 4} fontSize={11} textAnchor='end'>{formatAmount(total)} h played</text>
            </svg>
        </div>
    );
};
