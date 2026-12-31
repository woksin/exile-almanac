import { formatDate, formatDateTime } from './format';
import { dayKey, dayStart, MarkList, MarkWords, useMarkers } from './marks';

export interface TimePoint { at: Date; value: number }

const width = 1000;
const left = 74;

/** The nearest step a person would choose: 1, 2, 2.5 or 5 times a power of ten. */
const roundStep = (wanted: number) => {
    if (wanted <= 0) return 0;
    const power = 10 ** Math.floor(Math.log10(wanted));
    return power * ([1, 2, 2.5, 5].find(factor => factor * power >= wanted) ?? 10);
};

/** One value over time, as steps when the value holds until the next point. */
export const TimeChart = ({ points, format, label, height = 260, stepped, mark }: {
    points: TimePoint[]; format: (value: number) => string; label: string; height?: number; stepped?: boolean; mark?: { value: number; label: string };
}) => {
    const markers = useMarkers();
    if (points.length < 2) return <p className='quiet'>The chart appears after the second price.</p>;
    const base = height - 26;
    const times = points.map(point => new Date(point.at).getTime());
    const values = [...points.map(point => point.value), ...(mark ? [mark.value] : [])];
    const low = Math.min(...values);
    const high = Math.max(...values);
    const pad = (high - low || Math.abs(high) || 1) * 0.08;
    const from = times[0];
    const span = Math.max(1, times[times.length - 1] - from);
    const x = (time: number) => left + ((time - from) / span) * (width - left - 6);
    const y = (value: number) => base - ((value - low + pad) / (high - low + 2 * pad)) * (base - 10);
    const line = points.map((point, index) => index === 0 ? `M${x(times[0]).toFixed(1)} ${y(point.value).toFixed(1)}`
        : `${stepped ? `H${x(times[index]).toFixed(1)}V` : `L${x(times[index]).toFixed(1)} `}${y(point.value).toFixed(1)}`).join('');
    const step = roundStep((high - low) / 4);
    const levels = step > 0 ? Array.from({ length: 8 }, (_, index) => (Math.ceil(low / step) + index) * step).filter(value => value <= high) : [low];
    const to = times[times.length - 1];
    const shown = markers.filter(marker => marker.day >= dayKey(new Date(from)) && marker.day <= dayKey(new Date(to)));
    const places = shown.map(marker => x(Math.min(to, Math.max(from, dayStart(marker.day).getTime()))));
    return (
        <>
        <MarkWords markers={shown} places={places.map(place => place / width)} />
        <svg className='chart' viewBox={`0 0 ${width} ${height}`} role='img' aria-label={`${label}: from ${format(points[0].value)} to ${format(points[points.length - 1].value)}`}>
            {levels.map(value => (
                <g key={value}>
                    <line x1={left} x2={width} y1={y(value)} y2={y(value)} stroke='var(--rule)' />
                    <text x={left - 8} y={y(value) + 4} fontSize={12} textAnchor='end'>{format(value)}</text>
                </g>
            ))}
            {[0, 0.25, 0.5, 0.75, 1].map(part => (
                <text key={part} x={x(from + part * span)} y={height - 5} fontSize={12} textAnchor={part === 0 ? 'start' : part === 1 ? 'end' : 'middle'}>{(span < 3 * 86400000 ? formatDateTime : formatDate)(new Date(from + part * span))}</text>
            ))}
            <path d={`${line}V${base}H${left}Z`} fill='var(--verdigris)' opacity={0.1} />
            <path d={line} fill='none' stroke='var(--verdigris)' strokeWidth={2.2} strokeLinejoin='round' />
            {places.map((place, index) => <line key={shown[index].id} x1={place} x2={place} y1={0} y2={base} stroke='var(--brass)' strokeWidth={1} vectorEffect='non-scaling-stroke'><title>{shown[index].what}</title></line>)}
            {mark && <><line x1={left} x2={width} y1={y(mark.value)} y2={y(mark.value)} stroke='var(--brass)' strokeDasharray='6 5' /><text x={width - 4} y={y(mark.value) - 6} fontSize={13} textAnchor='end' style={{ fill: 'var(--brass)' }}>{mark.label}</text></>}
            {points.map((point, index) => <circle key={index} cx={x(times[index])} cy={y(point.value)} r={8} fill='transparent'><title>{`${formatDateTime(point.at)}: ${format(point.value)}`}</title></circle>)}
        </svg>
        <MarkList markers={shown} />
        </>
    );
};
