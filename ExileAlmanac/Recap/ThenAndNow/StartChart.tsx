import { useId } from 'react';
import { useWidth } from '../../Ui/useWidth';
import type { ClockPoint } from './ThenAndNow';

export interface ChartSide { name: string; length: number; points: ClockPoint[] }

const height = 170;
const left = 44;
const base = height - 22;
const top = 16;
const looks = [
    { colour: 'var(--verdigris)', dash: undefined, label: -7 },
    { colour: 'var(--brass)', dash: '7 4', label: 15 }
];

export const valueAt = (points: ClockPoint[], at: number) => points.reduce<number | undefined>((value, point) => point.at <= at ? point.value : value, undefined);

/** One number over the clock of two starts. Each line carries its name, and what lies past the common point is faint. */
export const StartChart = ({ sides, now, format, clock, label }: {
    sides: ChartSide[]; now: number; format: (value: number) => string; clock: (at: number) => string; label: string;
}) => {
    const [frame, width] = useWidth<HTMLDivElement>(360);
    const clip = useId();
    const end = Math.max(...sides.map(side => side.length), 0) || 1;
    const high = Math.max(...sides.flatMap(side => side.points.map(point => point.value)), 0) || 1;
    const x = (at: number) => left + (at / end) * (width - left - 4);
    const y = (value: number) => base - (value / high) * (base - top);
    const path = (points: ClockPoint[]) => points.map((point, index) => index === 0
        ? `M${x(point.at).toFixed(1)} ${y(point.value).toFixed(1)}`
        : `H${x(point.at).toFixed(1)}V${y(point.value).toFixed(1)}`).join('');
    const split = now > 0 ? x(now) : width;
    return (
        <div ref={frame}>
            <svg className='chart' viewBox={`0 0 ${width} ${height}`} role='img' aria-label={label}>
                <clipPath id={`${clip}-so-far`}><rect x={0} y={-10} width={split} height={height + 20} /></clipPath>
                <clipPath id={`${clip}-after`}><rect x={split} y={-10} width={Math.max(0, width - split) + 4} height={height + 20} /></clipPath>
                {[0, high].map(value => (
                    <g key={value}>
                        <line x1={left} x2={width} y1={y(value)} y2={y(value)} stroke='var(--rule)' />
                        <text x={left - 6} y={y(value) + 4} fontSize={12} textAnchor='end'>{format(value)}</text>
                    </g>
                ))}
                <text x={left} y={height - 5} fontSize={12}>{clock(0)}</text>
                <text x={width - 2} y={height - 5} fontSize={12} textAnchor='end'>{clock(end)}</text>
                {now > 0 && now < end && <line x1={split} x2={split} y1={top} y2={base} stroke='var(--rule)' strokeDasharray='2 3' />}
                {sides.map((side, index) => {
                    const look = looks[index];
                    const last = side.points[side.points.length - 1];
                    if (!last) return null;
                    const line = <path d={path(side.points)} fill='none' stroke={look.colour} strokeWidth={2.2} strokeDasharray={look.dash} />;
                    return (
                        <g key={index}>
                            <g clipPath={`url(#${clip}-so-far)`}>{line}</g>
                            <g clipPath={`url(#${clip}-after)`} opacity={0.35}>{line}</g>
                            {/* A single point has no line to see. */}
                            <circle cx={x(last.at)} cy={y(last.value)} r={3} fill={look.colour} />
                            <text x={Math.max(left + 90, x(last.at))} y={y(last.value) + look.label} fontSize={12} textAnchor='end' style={{ fill: look.colour, stroke: 'var(--ink-0)', strokeWidth: 4, paintOrder: 'stroke' }}>{side.name}</text>
                        </g>
                    );
                })}
            </svg>
        </div>
    );
};
