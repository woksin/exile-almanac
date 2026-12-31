import type { CharacterSummary } from './Listing/Listing';
import { formatDuration } from '../../Ui/format';

const width = 1000;
const height = 330;
const left = 34;
const right = 150;
const base = height - 26;
const colors = ['var(--verdigris)', 'var(--kind-map)', 'var(--kind-trial)', 'var(--kind-endgame)', 'var(--kind-campaign)', 'var(--chalk-2)'];

export const LevelCurves = ({ characters }: { characters: CharacterSummary[] }) => {
    const drawn = characters.filter(character => character.curve.length > 1).slice(0, colors.length);
    if (drawn.length === 0) return <p className='quiet'>The curve appears once a character has gained two levels.</p>;
    const longest = Math.max(...drawn.map(character => character.curve[character.curve.length - 1].playedSeconds), 3600);
    const highest = Math.ceil(Math.max(...drawn.flatMap(character => character.curve.map(point => point.level))) / 10) * 10;
    const x = (seconds: number) => left + (seconds / longest) * (width - left - right);
    const y = (level: number) => base - (level / highest) * (base - 12);
    const hourStep = [1, 2, 5, 10, 25, 50, 100, 250].find(step => longest / 3600 / step <= 8) ?? 500;
    const hourTicks = Array.from({ length: Math.floor(longest / 3600 / hourStep) + 1 }, (_, index) => index * hourStep);
    const ends = drawn.map(character => y(character.curve[character.curve.length - 1].level) + 4);
    // Keep the names readable when curves end close together.
    ends.map((end, index) => ({ end, index })).sort((a, b) => a.end - b.end).reduce((previous, { end, index }) => (ends[index] = Math.max(end, previous + 15)), -20);
    return (
        <div className='table-scroll'>
            <svg className='chart' style={{ minWidth: 640 }} viewBox={`0 0 ${width} ${height}`} role='img' aria-label='Level reached against time played for each character'>
                {Array.from({ length: highest / 10 + 1 }, (_, index) => index * 10).map(level => (
                    <g key={level}>
                        <line x1={left} x2={width - right} y1={y(level)} y2={y(level)} stroke='var(--rule)' />
                        <text x={left - 8} y={y(level) + 4} fontSize={12} textAnchor='end'>{level}</text>
                    </g>
                ))}
                {hourTicks.map(hour => <text key={hour} x={x(hour * 3600)} y={height - 6} fontSize={12} textAnchor='middle'>{hour} h</text>)}
                {drawn.map((character, index) => {
                    const end = character.curve[character.curve.length - 1];
                    return (
                        <g key={character.id}>
                            <path d={character.curve.map((point, position) => `${position ? 'L' : 'M'}${x(point.playedSeconds).toFixed(1)} ${y(point.level).toFixed(1)}`).join('')} fill='none' stroke={colors[index]} strokeWidth={2.2} strokeLinejoin='round' />
                            {character.curve.map((point, position) => (
                                <circle key={position} cx={x(point.playedSeconds)} cy={y(point.level)} r={7} fill='transparent'>
                                    <title>{`${character.id} reached level ${point.level} after ${formatDuration(point.playedSeconds)}, in ${point.areaName}`}</title>
                                </circle>
                            ))}
                            <circle cx={x(end.playedSeconds)} cy={y(end.level)} r={3.5} fill={colors[index]} />
                            <text x={x(end.playedSeconds) + 9} y={ends[index]} fontSize={14} style={{ fill: colors[index] }}>{character.id}, {end.level}</text>
                        </g>
                    );
                })}
            </svg>
        </div>
    );
};
