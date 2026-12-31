import type { LevelPoint } from '../../Journal/Characters/Listing/Listing';
import type { DayPlayed } from './Story';

/** Names a custom property from almanac.css, so the page and a saved picture use the same colours. */
export type Tone = `--${string}`;

export interface Shape { d: string; tone: Tone; stroke?: number }

/** A drawing as plain paths, so the same one can be put on the page and on a canvas. */
export interface Picture { shapes: Shape[]; labels?: { x: number; y: number; text: string }[] }

export const pictureWidth = 600;
export const pictureHeight = 420;

const muted: Tone = '--rule-strong';
const day = 86400000;
const longestCalendar = 120;
const at = (value: number) => value.toFixed(1);
const bar = (x: number, y: number, width: number, height: number) => `M${at(x)} ${at(y)}h${at(width)}v${at(height)}h${at(-width)}z`;

/** A column for each day, with room for days without play. One can stand out. */
export const drawDays = (days: DayPlayed[], tone: Tone, chosen?: DayPlayed): Picture => {
    const start = new Date(days[0].day).getTime();
    const spread = days.map(one => Math.round((new Date(one.day).getTime() - start) / day));
    const places = spread[spread.length - 1] < longestCalendar ? spread : days.map((_, index) => index);
    const step = pictureWidth / Math.max(places[places.length - 1] + 1, 7);
    const most = Math.max(...days.map(one => one.seconds));
    const paint = (wanted: (one: DayPlayed) => boolean) => days.map((one, index) => {
        const height = Math.max(3, one.seconds / most * (pictureHeight - 10));
        return wanted(one) ? bar(places[index] * step, pictureHeight - height, Math.max(1.5, step * 0.72), height) : '';
    }).join('');
    return chosen
        ? { shapes: [{ d: paint(one => one !== chosen), tone: muted }, { d: paint(one => one === chosen), tone }] }
        : { shapes: [{ d: paint(() => true), tone }] };
};

/** The hours of the day around a dial, midnight at the top. */
export const drawDial = (hours: number[], tone: Tone): Picture => {
    const [x, y, inner, outer] = [pictureWidth / 2, pictureHeight / 2, 46, 178];
    const most = Math.max(...hours);
    const busiest = hours.indexOf(most);
    const point = (radius: number, hour: number) => {
        const angle = hour / 12 * Math.PI - Math.PI / 2;
        return `${at(x + radius * Math.cos(angle))} ${at(y + radius * Math.sin(angle))}`;
    };
    const wedge = (hour: number) => {
        const radius = inner + (outer - inner) * hours[hour] / most;
        return `M${point(inner, hour + 0.06)}L${point(radius, hour + 0.06)}A${at(radius)} ${at(radius)} 0 0 1 ${point(radius, hour + 0.94)}L${point(inner, hour + 0.94)}A${inner} ${inner} 0 0 0 ${point(inner, hour + 0.06)}z`;
    };
    return {
        shapes: [
            { d: `M${x} ${y - outer}a${outer} ${outer} 0 1 1 -0.1 0z`, tone: '--rule-strong', stroke: 1.5 },
            { d: hours.map((seconds, hour) => seconds > 0 && hour !== busiest ? wedge(hour) : '').join(''), tone: '--kind-town' },
            { d: wedge(busiest), tone }
        ],
        labels: [{ x, y: 20, text: '0' }, { x: x + outer + 22, y: y + 8, text: '6' }, { x, y: pictureHeight - 2, text: '12' }, { x: x - outer - 22, y: y + 8, text: '18' }]
    };
};

/** Bars from the left to compare lengths; the first stands out. */
export const drawLengths = (values: number[], tone: Tone): Picture => {
    const most = Math.max(...values);
    const step = Math.min(pictureHeight / values.length, 110);
    const top = (pictureHeight - step * values.length) / 2;
    const lengths = values.map((value, index) => bar(0, top + index * step, Math.max(2, value / most * pictureWidth), step * 0.62));
    return { shapes: [{ d: lengths[0], tone }, { d: lengths.slice(1).join(''), tone: muted }] };
};

/** Scratches on a wall, crossed out in fives. */
export const drawTally = (count: number, tone: Tone): Picture => {
    const groups = Math.ceil(count / 5);
    const columns = groups <= 3 ? groups : Math.max(4, Math.ceil(Math.sqrt(groups * 1.4)));
    const rows = Math.ceil(groups / columns);
    const [width, height] = [pictureWidth / columns, Math.min(pictureHeight / rows, 230)];
    const top = (pictureHeight - height * rows) / 2;
    const marks = Array.from({ length: count }, (_, index) => {
        const group = Math.floor(index / 5);
        const left = (group % columns) * width + width * 0.08;
        const upper = top + Math.floor(group / columns) * height + height * 0.12;
        const lean = ((index * 7) % 5 - 2) * width * 0.012;
        const place = index % 5;
        return place === 4
            ? `M${at(left - width * 0.02)} ${at(upper + height * 0.58 + lean)}L${at(left + width * 0.76)} ${at(upper + height * 0.14 - lean)}`
            : `M${at(left + width * (0.08 + place * 0.18) + lean)} ${at(upper)}L${at(left + width * (0.08 + place * 0.18) - lean)} ${at(upper + height * 0.74)}`;
    });
    return { shapes: [{ d: marks.join(''), tone, stroke: Math.min(8, Math.max(1, width * 0.06)) }] };
};

/** A line over time, scaled to its own range, with its highest or last point marked. */
export const drawLine = (values: number[], tone: Tone, mark: 'highest' | 'last'): Picture => {
    const low = Math.min(...values);
    const range = Math.max(...values) - low || 1;
    const point = (index: number) => [14 + index / (values.length - 1) * (pictureWidth - 28), pictureHeight - 20 - (values[index] - low) / range * (pictureHeight - 40)];
    const [x, y] = point(mark === 'last' ? values.length - 1 : values.indexOf(Math.max(...values)));
    return {
        shapes: [
            { d: values.map((_, index) => `${index === 0 ? 'M' : 'L'}${point(index).map(at).join(' ')}`).join(''), tone, stroke: 5 },
            { d: `M${at(x - 11)} ${at(y)}a11 11 0 1 0 22 0a11 11 0 1 0 -22 0z`, tone: '--chalk' }
        ]
    };
};

/** Levels as stairs: a long tread is a level that took long. */
export const drawStairs = (curve: LevelPoint[], slowestLevel: number, tone: Tone): Picture => {
    const [first, last] = [curve[0], curve[curve.length - 1]];
    const x = (point: LevelPoint) => (point.playedSeconds - first.playedSeconds) / (last.playedSeconds - first.playedSeconds || 1) * (pictureWidth - 8) + 4;
    const y = (point: LevelPoint) => pictureHeight - 8 - (point.level - first.level) / (last.level - first.level || 1) * (pictureHeight - 16);
    const slowest = curve.findIndex(point => point.level === slowestLevel);
    return {
        shapes: [
            { d: curve.map((point, index) => index === 0 ? `M${at(x(point))} ${at(y(point))}` : `H${at(x(point))}V${at(y(point))}`).join(''), tone, stroke: 5 },
            ...slowest > 0 ? [{ d: `M${at(x(curve[slowest - 1]))} ${at(y(curve[slowest - 1]))}H${at(x(curve[slowest]))}`, tone: '--chalk' as Tone, stroke: 10 }] : []
        ]
    };
};
