import { formatDuration } from '../../Ui/format';
import type { SessionSummary } from './Listing/Listing';

export const TimeSplit = ({ session }: { session: SessionSummary }) => {
    const parts = [
        { label: 'Campaign', seconds: session.campaignSeconds, color: 'var(--kind-campaign)' },
        { label: 'Maps', seconds: session.mapSeconds, color: 'var(--kind-map)' },
        { label: 'Elsewhere', seconds: session.otherSeconds, color: 'var(--kind-unknown)' },
        { label: 'Town', seconds: session.townSeconds, color: 'var(--kind-town)' }
    ].filter(part => part.seconds > 0);
    const text = parts.map(part => `${part.label} ${formatDuration(part.seconds)}`).join(', ');
    return (
        <div role='img' aria-label={text} title={text} style={{ display: 'flex', height: '0.65rem' }}>
            {parts.map(part => <span key={part.label} style={{ flex: part.seconds, background: part.color }} />)}
        </div>
    );
};
