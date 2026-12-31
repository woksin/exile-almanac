import { formatDuration } from '../Ui/format';
import type { CampaignRun } from './Listing/Listing';

const width = 1000;
const left = 170;
const row = 44;
// Light and dark steps of the campaign colour, so acts stay apart without six unrelated hues.
const shades = ['#a9cfa3', '#7fae78', '#c0d6a0', '#5f9468', '#94bf8a', '#4d7f5b'];

/** Each character's campaign as one bar, split into acts, on a shared time axis. */
export const ActRace = ({ runs }: { runs: CampaignRun[] }) => {
    const longest = Math.max(...runs.map(run => run.seconds), 1);
    const height = runs.length * row + 8;
    return (
        <div className='table-scroll'>
            <svg className='chart' style={{ minWidth: 640 }} viewBox={`0 0 ${width} ${height}`} role='img' aria-label='Time each character spent in each act'>
                {runs.map((run, index) => {
                    let x = left;
                    return (
                        <g key={run.id}>
                            <text x={0} y={index * row + 24} fontSize={16} style={{ fill: 'var(--chalk)' }}>{run.id}</text>
                            {run.acts.map(act => {
                                const size = (act.seconds / longest) * (width - left - 90);
                                const from = x;
                                x += size;
                                return (
                                    <g key={act.act}>
                                        <title>{`Act ${act.act}: ${formatDuration(act.seconds)}, level ${act.levelAtEnd || 'unknown'} at the end`}</title>
                                        <rect x={from} y={index * row + 4} width={Math.max(0, size - 1.5)} height={30} fill={shades[(act.act - 1) % shades.length]} />
                                        {size > 22 && <text x={from + 6} y={index * row + 24} fontSize={14} style={{ fill: '#10201a' }}>{size > 60 ? `Act ${act.act}` : act.act}</text>}
                                    </g>
                                );
                            })}
                            <text x={x + 8} y={index * row + 24} fontSize={14}>{formatDuration(run.seconds)}</text>
                        </g>
                    );
                })}
            </svg>
        </div>
    );
};
