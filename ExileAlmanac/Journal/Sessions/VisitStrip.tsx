import { areaKinds } from '../../Ui/areaKinds';
import { formatDuration, formatTime } from '../../Ui/format';
import type { SessionVisit } from './Listing/Listing';

const width = 1000;
const height = 190;
const base = height - 22;

/** One session as a skyline: time runs along, area level goes up. */
export const VisitStrip = ({ visits }: { visits: SessionVisit[] }) => {
    const start = new Date(visits[0].enteredAt).getTime();
    const last = visits[visits.length - 1];
    const total = Math.max(1, (new Date(last.enteredAt).getTime() - start) / 1000 + last.seconds);
    const lowest = Math.min(...visits.map(visit => visit.areaLevel));
    const highest = Math.max(...visits.map(visit => visit.areaLevel));
    const x = (at: Date) => ((new Date(at).getTime() - start) / 1000 / total) * width;
    const y = (level: number) => base - 24 - ((level - lowest) / Math.max(1, highest - lowest)) * (base - 44);
    const step = [300, 900, 1800, 3600, 7200].find(candidate => total / candidate <= 9) ?? 14400;
    const ticks = Array.from({ length: Math.floor(total / step) + 1 }, (_, index) => index * step);
    return (
        <div className='table-scroll'>
            <svg className='chart' style={{ minWidth: 640 }} viewBox={`0 0 ${width} ${height}`} role='img' aria-label={`${visits.length} areas between level ${lowest} and ${highest}`}>
                {ticks.map(tick => (
                    <g key={tick}>
                        <line x1={(tick / total) * width} x2={(tick / total) * width} y1={8} y2={base + 5} stroke='var(--rule)' />
                        <text x={(tick / total) * width + 3} y={height - 4} fontSize={12}>{formatTime(new Date(start + tick * 1000))}</text>
                    </g>
                ))}
                {visits.map((visit, index) => {
                    const left = x(visit.enteredAt);
                    const size = Math.max(1, (visit.seconds / total) * width - 0.8);
                    const top = y(visit.areaLevel);
                    return (
                        <g key={index}>
                            <title>{`${visit.areaName}, level ${visit.areaLevel}, ${formatDuration(visit.seconds)}`}</title>
                            <rect x={left} y={top} width={size} height={base - top} fill={areaKinds[visit.kind].color} />
                            {size > 70 && <text x={left + 4} y={top - 5} fontSize={12}>{visit.areaName.slice(0, Math.floor(size / 6.2))}</text>}
                            {visit.deaths > 0 && <line x1={left + size / 2} x2={left + size / 2} y1={top - 3} y2={base + 5} stroke='var(--vermilion)' strokeWidth={2.5} />}
                        </g>
                    );
                })}
                <line x1={0} x2={width} y1={base} y2={base} stroke='var(--rule-strong)' />
            </svg>
        </div>
    );
};
