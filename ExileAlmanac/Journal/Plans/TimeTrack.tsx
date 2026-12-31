import { formatDuration } from '../../Ui/format';
import { EstimateBasis } from './Foreseeing/EstimateBasis';
import type { PlanOutlook } from './Foreseeing/PlanOutlook';

interface TimeTrackProps {
    minutes: number;
    outlook: PlanOutlook;
    played?: number;
    mapCounts: number[];
}

/** The time there is as a ruled line, with the plan laid along it and, once playing, the time played. */
export const TimeTrack = ({ minutes, outlook, played, mapCounts }: TimeTrackProps) => {
    const available = Math.max(60, minutes * 60);
    const length = Math.max(available, outlook.seconds, played ?? 0);
    const width = (seconds: number) => `${100 * seconds / length}%`;
    const maps = outlook.steps.map((step, index) => ({ step, index })).filter(({ step }) => step.basis === EstimateBasis.ownMaps && step.seconds > 0);
    const other = outlook.seconds - maps.reduce((sum, { step }) => sum + step.seconds, 0);
    return (
        <div className='plan-track' role='img' aria-label={`${formatDuration(available)} available, ${outlook.seconds > 0 ? `about ${formatDuration(outlook.seconds)} expected` : 'nothing that can be timed'}${played === undefined ? '' : `, ${formatDuration(played)} played`}.`}>
            <div className='plan-lane'>
                {maps.map(({ step, index }) => (
                    <div key={index} className='plan-maps' style={{ width: width(step.seconds) }}>
                        {mapCounts[index] <= 40 ? Array.from({ length: mapCounts[index] }, (_, map) => <span key={map} />) : <span />}
                    </div>
                ))}
                {other > 0 && <div className='plan-levels' style={{ width: width(other) }} />}
                {outlook.seconds > available && <div className='plan-over' style={{ left: width(available) }} />}
            </div>
            {played !== undefined && <div className='plan-lane played'><div style={{ width: width(played) }} /></div>}
            <div className='plan-end' style={{ left: width(available) }} />
            <div className='plan-scale'>
                <span>{outlook.seconds > 0 ? `Plan: about ${formatDuration(outlook.seconds)}` : 'Plan: cannot be timed'}{played !== undefined && <em>Played: {formatDuration(played)}</em>}</span>
                <span>You have {formatDuration(available)}</span>
            </div>
        </div>
    );
};
