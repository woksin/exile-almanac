import { formatDateTime, formatDuration, plural } from '../Ui/format';
import { Section } from '../Ui/Page';
import { Notice } from '../Ui/QueryView';
import { formatStat, slotLabels, statLabels } from './gearLabels';
import { ResistanceTable } from './ResistanceTable';
import type { GearPeriod, SlotChange } from './Worn/Worn';

const describe = ({ slot, item, before }: SlotChange) =>
    `${slotLabels[slot]}: ${item ? `${item}${before ? ` in place of ${before}` : ''}` : `${before} taken off`}`;

const levels = ({ level, levelAfter }: GearPeriod) => {
    if (levelAfter === 0) return 'level not known';
    if (level === 0) return `up to level ${levelAfter}`;
    return level === levelAfter ? `level ${level}` : `level ${level} to ${levelAfter}`;
};

const Period = ({ period }: { period: GearPeriod }) => {
    const deaths = period.deaths.reduce((sum, area) => sum + area.count, 0);
    return (
        <li className='offer'>
            <h3>{formatDateTime(period.from)} to {period.to ? formatDateTime(period.to) : 'now'}</h3>
            <p className='quiet'>{levels(period)}, {formatDuration(period.playedSeconds)} played</p>
            {period.changes.length > 0
                ? <ul className='facts'>{period.changes.map(change => <li key={change.slot}>{describe(change)}</li>)}</ul>
                : <p>Before you noted any gear.</p>}
            {deaths > 0 && <p><span className='bad'>{plural(deaths, 'death')}</span>: {period.deaths.map(area => `${area.act > 0 ? `act ${area.act}, ` : ''}${area.areaName}${area.count > 1 ? ` (${area.count})` : ''}`).join('; ')}</p>}
            {period.worn.length > 0 && (
                <details>
                    <summary>What you wore</summary>
                    <ul className='facts'>{period.worn.map(worn => <li key={worn.slot}>{slotLabels[worn.slot]}: {worn.item.name}</li>)}</ul>
                    <p>From gear: {period.totals.filter(total => total.value !== 0).map(total => `${statLabels[total.stat]} ${formatStat(total.stat, total.value)}`).join(', ') || 'nothing that is added up here'}.</p>
                    <ResistanceTable resistances={period.resistances} />
                </details>
            )}
        </li>
    );
};

export const HistorySection = ({ history }: { history: GearPeriod[] }) => (
    <Section title='What you wore when' note='Changes within ten minutes of each other are shown as one.'>
        {history.length > 0
            ? <ul className='offers'>{history.map(period => <Period key={String(period.from)} period={period} />)}</ul>
            : <Notice title='No gear noted yet'>Put an item in a slot above. You can say since when you wore it, so old deaths line up with old gear.</Notice>}
    </Section>
);
