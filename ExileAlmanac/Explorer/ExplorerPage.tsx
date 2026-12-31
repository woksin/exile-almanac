import { useRef, type UIEvent } from 'react';
import { PivotViewer, type PivotDimension, type PivotFilter } from '@cratis/components/PivotViewer';
import { NothingRecorded } from '../Journal/LogFile/NothingRecorded';
import { areaKinds } from '../Ui/areaKinds';
import { formatDateTime, formatDuration, plural } from '../Ui/format';
import { Figure, Figures, Page } from '../Ui/Page';
import { QueryView } from '../Ui/QueryView';
import { ExploredVisits, type ExploredVisit } from './Listing/Listing';

const weekdays = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
const lengths = ['Under 1 min', '1 to 5 min', '5 to 10 min', '10 to 20 min', 'Over 20 min'];
const lengthOf = (visit: ExploredVisit) => [60, 300, 600, 1200].findIndex(limit => visit.seconds < limit);
const inOrder = (order: string[]) => (one: { label: string }, other: { label: string }) => order.indexOf(one.label) - order.indexOf(other.label);
const byValue = (one: { value: unknown }, other: { value: unknown }) => Number(one.value) - Number(other.value);
const levelBand = (visit: ExploredVisit) => Math.floor(visit.areaLevel / 10) * 10;

const dimensions: PivotDimension<ExploredVisit>[] = [
    { key: 'kind', label: 'Kind of place', getValue: visit => areaKinds[visit.kind].label },
    { key: 'character', label: 'Character', getValue: visit => visit.character || 'Unknown' },
    { key: 'length', label: 'Length of stay', getValue: visit => lengths.at(lengthOf(visit)), sort: inOrder(lengths) },
    { key: 'level', label: 'Area level', getValue: levelBand, formatValue: value => `${String(value)} to ${Number(value) + 9}`, sort: byValue },
    { key: 'weekday', label: 'Day of the week', getValue: visit => weekdays[new Date(visit.enteredAt).getDay()], sort: inOrder([...weekdays.slice(1), weekdays[0]]) },
    { key: 'hour', label: 'Hour of the day', getValue: visit => new Date(visit.enteredAt).getHours(), formatValue: value => `${String(value).padStart(2, '0')}:00`, sort: byValue },
    { key: 'deaths', label: 'Deaths', getValue: visit => visit.deaths, sort: byValue },
    { key: 'area', label: 'Area', getValue: visit => visit.areaName }
];

const filters: PivotFilter<ExploredVisit>[] = [
    { key: 'kind', label: 'Kind of place', getValue: visit => areaKinds[visit.kind].label, multi: true },
    { key: 'character', label: 'Character', getValue: visit => visit.character || 'Unknown', multi: true },
    { key: 'died', label: 'Outcome', getValue: visit => visit.deaths > 0 ? 'Died' : 'Survived', multi: true },
    { key: 'areaLevel', label: 'Area level', getValue: visit => visit.areaLevel, type: 'number' },
    { key: 'minutes', label: 'Minutes', getValue: visit => Math.round(visit.seconds / 60), type: 'number' }
];

const Details = ({ visit }: { visit: ExploredVisit }) => (
    <Figures>
        <Figure label='Entered' value={formatDateTime(visit.enteredAt)} />
        <Figure label='Stayed' value={formatDuration(visit.seconds)} />
        <Figure label='Area level' value={String(visit.areaLevel)} />
        {visit.character && <Figure label={visit.character} value={visit.characterLevel > 0 ? `level ${visit.characterLevel}` : 'level unknown'} />}
        {visit.levels > 0 && <Figure label='Gained' value={plural(visit.levels, 'level')} />}
        {visit.deaths > 0 && <Figure label='Lost' value={plural(visit.deaths, 'life', 'lives')} tone='bad' />}
    </Figures>
);

export const ExplorerPage = () => {
    const [visits] = ExploredVisits.use();
    // The viewer takes its first cards for a zoom and jumps to the last one, so it is held at the top until it is used.
    const used = useRef(false);
    const use = () => { used.current = true; };
    const holdAtTop = (event: UIEvent) => {
        if (!used.current && event.target instanceof Element && event.target.scrollTop > 0) event.target.scrollTop = 0;
    };
    return (
        <Page title='Explorer' lead='Every area you entered as one card. Group and filter them to answer your own questions.'>
            <QueryView result={visits} empty={<NothingRecorded />}>
                {rows => (
                    <div style={{ display: 'flex', height: 'min(46rem, 78vh)', minHeight: '30rem' }} onScrollCapture={holdAtTop} onWheelCapture={use} onPointerDownCapture={use} onKeyDownCapture={use}>
                        <PivotViewer<ExploredVisit>
                            data={rows} labels={{ itemCount: count => plural(count, 'area'), collection: 'All', grouped: 'Grouped' }} dimensions={dimensions} filters={filters} defaultDimensionKey='kind' getItemId={visit => visit.id} searchFields={[visit => visit.areaName, visit => visit.character]}
                            cardRenderer={visit => ({ title: visit.areaName, labels: ['Entered', 'Stayed', 'Level', 'Deaths', 'Played by'], values: [formatDateTime(visit.enteredAt), formatDuration(visit.seconds), String(visit.areaLevel), String(visit.deaths), visit.character || 'Unknown'] })}
                            detailRenderer={visit => <Details visit={visit} />} />
                    </div>
                )}
            </QueryView>
        </Page>
    );
};
