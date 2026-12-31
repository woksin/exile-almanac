import { formatDate } from '../../Ui/format';
import { dayKey, dayStart, useMarkers } from '../../Ui/marks';

/** Says what was marked inside the compared play, because a difference may come from that and not from the player. */
export const MarksBetween = ({ from }: { from?: Date }) => {
    const markers = useMarkers();
    if (!from) return null;
    const first = dayKey(new Date(from));
    const between = markers.filter(marker => marker.day > first && marker.day <= dayKey(new Date()));
    return between.length === 0 ? null : (
        <div role='note' style={{ marginBottom: '1rem', maxWidth: '70ch' }}>
            <p>Something was marked inside the time compared here, so a difference may not be about you:</p>
            <ul>{between.map(marker => <li key={marker.id}>{marker.what}, {formatDate(dayStart(marker.day))}</li>)}</ul>
        </div>
    );
};
