import { Fragment } from 'react';
import { Link } from 'react-router-dom';
import { UnitPicker } from '../../../Market/UnitPicker';
import type { Money } from '../../../Market/units';
import { useMarket } from '../../../Market/useMarket';
import { formatAmount, formatDateTime, plural } from '../../../Ui/format';
import { Page, Section } from '../../../Ui/Page';
import { Notice } from '../../../Ui/QueryView';
import { HoursChart } from './HoursChart';
import { HoursInLeague, type CountStretch, type StrategyRange } from './Reading';

const played = (hours: number) => `${formatAmount(hours)} h`;
const shown = (value: number | null | undefined, format: (amount: number) => string) => value == null ? 'Not known' : format(value);

/** The known parts of the item change, only those there were. */
const parts = (row: CountStretch, money: Money) => {
    const known = [
        row.soldDivine !== 0 && `sales brought ${money.format(row.soldDivine)}`,
        row.craftDivine !== 0 && `crafts cost ${money.format(row.craftDivine)}`,
        !!row.boughtDivine && `bought items cost ${money.format(row.boughtDivine)}`,
    ].filter(Boolean);
    return known.length === 0 ? 'No sales, crafts or bought items recorded.' : `Of that, ${known.join(', ')}, and everything else came to ${money.format(row.everythingElse)}.`;
};

const Stretches = ({ rows, money }: { rows: CountStretch[]; money: Money }) => (
    <div className='table-scroll' role='region' aria-label='Stash stretches' tabIndex={0}>
        <table className='ledger'>
            <thead><tr>
                <th scope='col'>Between</th><th scope='col' className='r'>Hours</th><th scope='col' className='r'>Maps</th>
                <th scope='col' className='r'>Item change</th><th scope='col' className='r'>Per hour</th><th scope='col' className='r'>Per map</th><th scope='col' className='r'>Price change</th>
            </tr></thead>
            <tbody>{rows.map(row => (
                <Fragment key={row.id}>
                    <tr className='has-note'>
                        <td className='nowrap'>{formatDateTime(row.from)} to {formatDateTime(row.to)}</td>
                        <td className='r'>{shown(row.hours, played)}</td><td className='r'>{shown(row.maps, String)}</td>
                        <td className='r'>{money.format(row.fromItems)}</td><td className='r'>{shown(row.perHour, money.format)}</td>
                        <td className='r'>{shown(row.perMap, money.format)}</td><td className='r quiet'>{money.format(row.fromPrices)}</td>
                    </tr>
                    <tr><td colSpan={7} className='quiet'><div className='row-note'>
                        <p>{parts(row, money)}</p>
                        {row.strategies.length > 0 && <p>{row.strategies.map(share => `${share.name}: ${played(share.hours)}, ${plural(share.maps, 'map')}`).join(' · ')}</p>}
                    </div></td></tr>
                </Fragment>
            ))}</tbody>
        </table>
    </div>
);

const Strategies = ({ rows, money }: { rows: StrategyRange[]; money: Money }) => (
    <Section title='Ranges by strategy' note='A range needs at least three stretches with 90% or more of their play under the same strategy.'>
        {rows.length === 0 ? <p>Play under a named strategy and save a count after each stretch.</p> : (
            <dl>{rows.map(row => (
                <div key={String(row.id)}>
                    <dt>{row.name}</dt>
                    <dd>{row.low != null && row.high != null
                        ? <>Range: {money.format(row.low)} to {money.format(row.high)} per hour over {plural(row.stretches, 'stretch', 'stretches')}.</>
                        : <>Needs {plural(row.moreCounts, 'more count', 'more counts')} after playing mostly this strategy.</>}</dd>
                </div>
            ))}</dl>
        )}
    </Section>
);

export const HoursPage = () => {
    const { league, source, money } = useMarket();
    const [result] = HoursInLeague.when(league.length > 0).use({ league });
    const report = result.data?.[0];
    return (
        <Page title='What your hours brought' lead={`What changed between stash counts in ${league || 'this league'}.`} actions={<UnitPicker />}>
            {!result.isAuthorized || result.hasExceptions || !result.isValid ? (
                <Notice title='Could not load your stash stretches' failed>Try reloading the page.</Notice>
            ) : !source || !result.isReady ? (
                <p className='quiet' role='status'>Loading…</p>
            ) : !result.isSuccess ? (
                <Notice title='Could not load your stash stretches' failed>Try reloading the page.</Notice>
            ) : !report ? (
                <Notice title='Two stash counts are needed' actions={<Link to='/worth'>Count your stash</Link>}>Save a count in Worth, play, then count the same items again.</Notice>
            ) : (
                <>
                    <Section title='Item change per hour' note='Each bar is as wide as the hours played and as high as the item change per hour. Price moves are left out.'>
                        <HoursChart stretches={report.stretches} money={money} />
                    </Section>
                    <Section title='Between counts' note='Newest first'>
                        <Stretches rows={report.stretches} money={money} />
                        <p className='quiet' style={{ marginTop: '1rem' }}>Only counted items are included. Count more often to get a clearer picture. Values use the currency setting above.</p>
                        <p className='quiet'>The log and wanted items do not name a league, so play and bought items are matched by time, which is a guess. They are left out when stash or trade history from another league overlaps the stretch.</p>
                        <details className='prose'>
                            <summary>How the numbers fit together</summary>
                            <p>Sales can already be in the next count, so they explain part of the item change instead of adding to it. Crafts and bought items explain some of what you spent. Everything else is the item change left after those parts, not a record of drops.</p>
                        </details>
                    </Section>
                    <Strategies rows={report.strategyRanges} money={money} />
                </>
            )}
        </Page>
    );
};
