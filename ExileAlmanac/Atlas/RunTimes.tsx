import { formatDateTime, formatDuration, plural } from '../Ui/format';
import type { MapRun } from './Runs/Listing/Listing';

const width = 1000;
const height = 200;
const base = height - 8;
const left = 60;

/** The latest runs as bars, oldest to newest: height is time inside, a red foot is a death. */
export const RunTimes = ({ runs }: { runs: MapRun[] }) => {
    const shown = runs.slice(0, 80).reverse();
    if (shown.length < 3) return null;
    // One run left open overnight should not flatten the rest.
    const sorted = shown.map(run => run.seconds).sort((one, other) => one - other);
    const top = Math.max(60, Math.min(sorted[sorted.length - 1], sorted[Math.floor(sorted.length * 0.9)] * 1.6));
    const slot = (width - left) / shown.length;
    const y = (seconds: number) => base - (Math.min(seconds, top) / top) * (base - 12);
    return (
        <svg className='chart' viewBox={`0 0 ${width} ${height}`} role='img' aria-label={`Time inside the last ${shown.length} maps`}>
            {[0.5, 1].map(part => <g key={part}><line x1={left} x2={width} y1={y(top * part)} y2={y(top * part)} stroke='var(--rule)' /><text x={left - 8} y={y(top * part) + 4} fontSize={12} textAnchor='end'>{formatDuration(top * part)}</text></g>)}
            {shown.map((run, index) => (
                <g key={run.id}>
                    <title>{`${run.areaName}, ${formatDateTime(run.startedAt)}: ${formatDuration(run.seconds)}, ${plural(run.deaths, 'death')}`}</title>
                    <rect x={left + index * slot} width={Math.max(1, Math.min(slot - 2, 26))} y={y(run.seconds)} height={Math.max(1, base - y(run.seconds))} fill='var(--kind-map)' />
                    {run.deaths > 0 && <rect x={left + index * slot} width={Math.max(1, Math.min(slot - 2, 26))} y={base - 5} height={9} fill='var(--vermilion)' />}
                </g>
            ))}
        </svg>
    );
};
