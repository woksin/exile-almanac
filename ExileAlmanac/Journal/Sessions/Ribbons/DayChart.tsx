import { useMemo } from 'react';
import { useNavigate } from 'react-router-dom';
import type { AreaKind } from '../../Areas/AreaKind';
import { AreaKind as Kinds } from '../../Areas/AreaKind';
import { pageAddress } from '../../../Layout/pageAddress';
import { areaKinds } from '../../../Ui/areaKinds';
import { formatDate, formatDuration, formatTime, plural } from '../../../Ui/format';
import { useWidth } from '../../../Ui/useWidth';
import { dayKey, MarkList, numberOf, useMarkers } from '../../../Ui/marks';
import type { PlayRibbon } from './Ribbons';

const day = 86400;
const left = 92;
const row = 26;
const top = 22;
const step = 3 * 3600;

interface Piece { key: string; ribbon: PlayRibbon; from: number; to: number; stretches: { kind: AreaKind; from: number; to: number }[]; deaths: number[]; levels: number[] }
interface Day { date: Date; seconds: number; pieces: Piece[] }

const midnight = (at: Date) => new Date(at.getFullYear(), at.getMonth(), at.getDate());

/** Cuts sessions at midnight, so a late night fills the end of one day and the start of the next. */
const toDays = (ribbons: PlayRibbon[], count: number): Day[] => {
    const days = new Map<number, Day>();
    for (const ribbon of ribbons) {
        const start = new Date(ribbon.startedAt);
        const length = (new Date(ribbon.endedAt).getTime() - start.getTime()) / 1000;
        for (let date = midnight(start); ; date = new Date(date.getFullYear(), date.getMonth(), date.getDate() + 1)) {
            const offset = (start.getTime() - date.getTime()) / 1000;
            if (offset + length < 0 || offset < -length) break;
            const clip = (seconds: number) => Math.min(day, Math.max(0, seconds + offset));
            const inside = (seconds: number) => seconds + offset >= 0 && seconds + offset < day;
            const from = clip(0);
            const to = clip(length);
            if (to <= from && offset < 0) break;
            const entry = days.get(date.getTime()) ?? { date, seconds: 0, pieces: [] };
            entry.seconds += to - from;
            entry.pieces.push({
                key: `${ribbon.id}:${date.getTime()}`, ribbon, from, to,
                stretches: ribbon.stretches.map(stretch => ({ kind: stretch.kind, from: clip(stretch.from), to: clip(stretch.from + stretch.seconds) })).filter(stretch => stretch.to > stretch.from),
                deaths: ribbon.deaths.filter(inside).map(clip), levels: ribbon.levels.filter(inside).map(clip)
            });
            days.set(date.getTime(), entry);
            if (offset + length < day) break;
        }
    }
    return [...days.values()].sort((a, b) => b.date.getTime() - a.date.getTime()).slice(0, count);
};

const describe = ({ ribbon }: Piece) => {
    const seconds = (new Date(ribbon.endedAt).getTime() - new Date(ribbon.startedAt).getTime()) / 1000;
    return [`${formatTime(ribbon.startedAt)} to ${formatTime(ribbon.endedAt)}, ${formatDuration(seconds)}`, ribbon.character,
        ribbon.deaths.length > 0 && plural(ribbon.deaths.length, 'death'), ribbon.levels.length > 0 && `${plural(ribbon.levels.length, 'level')} gained`].filter(Boolean).join('. ');
};

/** The almanac's chart of play: one line per day, coloured by kind of place. Hours no day has any play in are left out at both ends. */
export const DayChart = ({ ribbons, days = 14 }: { ribbons: PlayRibbon[]; days?: number }) => {
    const navigate = useNavigate();
    const rows = useMemo(() => toDays(ribbons, days), [ribbons, days]);
    const markers = useMarkers();
    const oldest = rows.length > 0 ? dayKey(rows[rows.length - 1].date) : '';
    const shown = oldest ? markers.filter(marker => marker.day >= oldest && marker.day <= dayKey(new Date())) : [];
    // Rows are only days with play, so a mark sits on the first day played on or after it.
    const rowOf = (day: string) => rows.reduce((found, entry, index) => dayKey(entry.date) >= day ? index : found, -1);
    const [frame, frameWidth] = useWidth<HTMLDivElement>(1000);
    const width = Math.max(320, frameWidth);
    const pieces = rows.flatMap(entry => entry.pieces);
    const first = Math.floor(Math.min(day - step, ...pieces.map(piece => piece.from)) / step) * step;
    const last = Math.max(first + step, Math.ceil(Math.max(0, ...pieces.map(piece => piece.to)) / step) * step);
    const hours = Array.from({ length: (last - first) / step + 1 }, (_, index) => (first + index * step) / 3600);
    const x = (seconds: number) => left + ((seconds - first) / (last - first)) * (width - left);
    const height = top + rows.length * row + 4;
    const kinds = [...new Set(ribbons.flatMap(ribbon => ribbon.stretches.map(stretch => stretch.kind)))].sort();
    return (
        <div>
            <div ref={frame}>
                <svg className='chart' viewBox={`0 0 ${width} ${height}`} role='group' aria-label={`When you played, ${plural(rows.length, 'day')}`}>
                    {hours.map(hour => (
                        <g key={hour}>
                            <line x1={x(hour * 3600)} x2={x(hour * 3600)} y1={top - 5} y2={height} stroke='var(--rule)' />
                            <text x={x(hour * 3600)} y={11} fontSize={12} textAnchor={hour * 3600 === last ? 'end' : hour * 3600 === first ? 'start' : 'middle'}>{String(hour).padStart(2, '0')}</text>
                        </g>
                    ))}
                    {rows.map((entry, index) => {
                        const y = top + index * row;
                        return (
                            <g key={entry.date.getTime()}>
                                <line x1={0} x2={width} y1={y + row - 1} y2={y + row - 1} stroke='var(--rule)' />
                                <text x={0} y={y + 17} fontSize={13}>{formatDate(entry.date)}</text>
                                {entry.pieces.map(piece => (
                                    <a key={piece.key} href={pageAddress(`/sessions/${piece.ribbon.id}`)} aria-label={describe(piece)}
                                        onClick={event => { if (event.metaKey || event.ctrlKey) return; event.preventDefault(); navigate(`/sessions/${piece.ribbon.id}`); }}>
                                        <title>{describe(piece)}</title>
                                        <rect x={x(piece.from)} y={y + 4} width={Math.max(3, x(piece.to) - x(piece.from))} height={row - 9} fill='var(--ink-3)' />
                                        {piece.stretches.map((stretch, position) => (
                                            <rect key={position} x={x(stretch.from)} width={Math.max(0.6, x(stretch.to) - x(stretch.from))} fill={areaKinds[stretch.kind].color}
                                                y={stretch.kind === Kinds.town || stretch.kind === Kinds.hideout ? y + 11 : y + 4}
                                                height={stretch.kind === Kinds.town || stretch.kind === Kinds.hideout ? row - 16 : row - 9} />
                                        ))}
                                        {piece.levels.map((at, position) => <rect key={position} x={x(at) - 2} y={y + 1} width={4} height={4} fill='var(--chalk)' transform={`rotate(45 ${x(at)} ${y + 3})`} />)}
                                        {piece.deaths.map((at, position) => <line key={position} x1={x(at)} x2={x(at)} y1={y} y2={y + row - 2} stroke='var(--vermilion)' strokeWidth={2} />)}
                                    </a>
                                ))}
                            </g>
                        );
                    })}
                    {rows.map((entry, index) => {
                        const here = shown.flatMap((marker, position) => rowOf(marker.day) === index ? [position] : []);
                        if (here.length === 0) return null;
                        const y = top + index * row;
                        return (
                            <g key={`mark-${entry.date.getTime()}`}>
                                <title>{here.map(position => shown[position].what).join(', ')}</title>
                                <line x1={left - 3} x2={left - 3} y1={y} y2={y + row - 1} stroke='var(--brass)' strokeWidth={1} />
                                <text x={left - 6} y={y + 11} fontSize={11} textAnchor='end' style={{ fill: 'var(--brass)' }}>{numberOf(here)}</text>
                            </g>
                        );
                    })}
                </svg>
            </div>
            <MarkList markers={shown} />
            <div className='legend' style={{ marginTop: '0.75rem' }}>
                {kinds.map(kind => <span key={kind} className='kind' style={{ '--kind': areaKinds[kind].color } as React.CSSProperties}>{areaKinds[kind].label}</span>)}
                <span className='death-mark'>Death</span>
                <span className='level-mark'>Level gained</span>
            </div>
        </div>
    );
};
