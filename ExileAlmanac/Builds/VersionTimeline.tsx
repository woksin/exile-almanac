import type { LevelPoint } from '../Journal/Characters/Listing/Listing';
import { formatDate, plural } from '../Ui/format';
import type { BuildStep } from './Comparing/Comparing';

const width = 1000;
const height = 190;
const left = 40;
const base = height - 26;

/** The character's level over time, with a numbered line where each version began. */
export const VersionTimeline = ({ steps, curve, until }: { steps: BuildStep[]; curve: LevelPoint[]; until?: Date }) => {
    const oldest = [...steps].reverse();
    const at = (value: Date) => new Date(value).getTime();
    const times = [...oldest.map(step => at(step.usedFrom)), ...curve.map(point => at(point.at)), ...(until ? [at(until)] : [])];
    const from = Math.min(...times);
    const span = Math.max(1, Math.max(...times) - from);
    const levels = curve.map(point => point.level);
    const low = Math.min(...levels);
    const high = Math.max(...levels);
    const x = (time: number) => left + ((time - from) / span) * (width - left - 16);
    const y = (level: number) => base - ((level - low) / Math.max(1, high - low)) * (base - 34);
    const line = curve.map((point, index) => index === 0 ? `M${x(at(point.at)).toFixed(1)} ${y(point.level).toFixed(1)}` : `H${x(at(point.at)).toFixed(1)}V${y(point.level).toFixed(1)}`).join('')
        + (until && curve.length > 0 ? `H${x(at(until)).toFixed(1)}` : '');
    return (
        <svg className='chart' viewBox={`0 0 ${width} ${height}`} role='img' aria-label={`${plural(steps.length, 'version')} between ${formatDate(oldest[0].usedFrom)} and ${formatDate(oldest[oldest.length - 1].usedFrom)}${curve.length > 0 ? `, with the level going from ${low} to ${high}` : ''}`}>
            <line x1={left} x2={width} y1={base} y2={base} stroke='var(--rule-strong)' />
            {curve.length > 0 && [...new Set([low, high])].map(level => <text key={level} x={left - 8} y={y(level) + 5} fontSize={15} textAnchor='end'>{level}</text>)}
            <path d={line} fill='none' stroke='var(--verdigris)' strokeWidth={2.2} />
            {oldest.map((step, index) => (
                <g key={String(step.id)}>
                    <line x1={x(at(step.usedFrom))} x2={x(at(step.usedFrom))} y1={22} y2={base} stroke='var(--brass)' strokeDasharray='6 5' />
                    <text x={x(at(step.usedFrom))} y={16} fontSize={16} textAnchor='middle' style={{ fill: 'var(--brass)' }}>{index + 1}</text>
                </g>
            ))}
            <text x={left} y={height - 5} fontSize={14}>{formatDate(new Date(from))}</text>
            <text x={width} y={height - 5} fontSize={14} textAnchor='end'>{formatDate(new Date(from + span))}</text>
        </svg>
    );
};
