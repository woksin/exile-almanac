import { AllMarkers, type Marker } from '../Journal/Markers/Listing/Listing';
import { formatDate } from './format';
import { useWidth } from './useWidth';

/** The day a moment falls on where the player is, as yyyy-MM-dd. */
export const dayKey = (at: Date) => `${at.getFullYear()}-${String(at.getMonth() + 1).padStart(2, '0')}-${String(at.getDate()).padStart(2, '0')}`;

/** The start of a yyyy-MM-dd day where the player is. */
export const dayStart = (day: string) => {
    const [year, month, date] = day.split('-').map(Number);
    return new Date(year, month - 1, date);
};

export const useMarkers = (): Marker[] => AllMarkers.use()[0].data ?? [];

/** The numbers, as in the list under the chart, of marks that share a place. */
export const numberOf = (positions: number[]) => positions.length > 1 ? `${positions[0] + 1}-${positions[positions.length - 1] + 1}` : String(positions[0] + 1);

const tooClose = 30;

/** Marks too close together to be told apart, as one place with all their positions. */
const grouped = (pixels: number[]) => {
    const groups: { at: number; positions: number[] }[] = [];
    pixels.forEach((at, position) => {
        const last = groups[groups.length - 1];
        if (last && at - last.at < tooClose) last.positions.push(position);
        else groups.push({ at, positions: [position] });
    });
    return groups;
};

/**
 * The words above the lines of a chart, as HTML so they stay readable when the chart shrinks. A word is written where
 * there is room for it before the next line; elsewhere its number stands for it. Marks too close together share one.
 */
export const MarkWords = ({ markers, places }: { markers: Marker[]; places: number[] }) => {
    const [frame, width] = useWidth<HTMLDivElement>(360);
    if (markers.length === 0) return null;
    const groups = grouped(places.map(place => place * width));
    return (
        <div ref={frame} className='mark-words' aria-hidden='true'>
            {groups.map(({ at, positions }, index) => {
                const words = positions.length === 1 ? `${numberOf(positions)} ${markers[positions[0]].what}` : '';
                const room = (index + 1 < groups.length ? groups[index + 1].at - tooClose / 2 : width) - at;
                const fits = words !== '' && width > 500 && words.length * 8 < room;
                return <span key={positions[0]} style={{ left: at, transform: fits ? undefined : 'translateX(-50%)' }}>{fits ? words : numberOf(positions)}</span>;
            })}
        </div>
    );
};

/** The marks of a chart, numbered as on it. */
export const MarkList = ({ markers }: { markers: Marker[] }) => markers.length === 0 ? null : (
    <ol className='mark-list' aria-label='Marked days'>
        {markers.map(marker => <li key={marker.id}>{formatDate(dayStart(marker.day))}: {marker.what}</li>)}
    </ol>
);
