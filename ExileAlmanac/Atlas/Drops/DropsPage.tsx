import { useMemo, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { UnitPicker } from '../../Market/UnitPicker';
import { useMarket } from '../../Market/useMarket';
import { formatWhole } from '../../Ui/format';
import { Figure, Figures, Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { AddDrop } from './AddDrop';
import { DropRow } from './DropRow';
import { CurrentDropLog } from './Listing/Drop';
import { AllDrops } from './Listing/Listing';
import { LoggingSection } from './LoggingSection';
import { LatestMaps } from './Maps/Maps';
import { MapsThatCount } from './MapsThatCount';
import { RatesPerMap } from './Rates/Rates';
import { RateSection } from './RateSection';

const step = 20;

export const DropsPage = () => {
    const { league, prices, money } = useMarket();
    const [logs] = CurrentDropLog.use();
    const [maps] = LatestMaps.use();
    const [drops] = AllDrops.use();
    const [rates] = RatesPerMap.use();
    const [shown, setShown] = useState(step);
    const names = useMemo(() => (prices.data ?? []).map(price => price.name), [prices.data]);
    const log = logs.data?.[0];
    const runs = maps.data ?? [];
    return (
        <Page title='Drops' lead='What your maps gave, what it was worth, and how often to expect it, going by your own maps only.' actions={<UnitPicker />}>
            {!logs.isPerforming && <LoggingSection log={log} runs={runs} />}
            <AddDrop league={league} names={names} runs={runs} logging={logs.isPerforming || (log?.on ?? false)} />
            <QueryView result={drops} empty={<Section title='What dropped'><Notice title='No drops yet'>Add the first one above. It goes to the map you are in, or were in last.</Notice></Section>}>
                {all => {
                    const known = all.filter(drop => drop.thenDivine != null && drop.nowDivine != null);
                    return (
                        <Section title='What dropped' note='Prices are those of the exchange. Rare, magic and unique items have none.'>
                            <Figures>
                                <Figure label='Drops' value={formatWhole(all.length)} />
                                <Figure label='Worth that day' value={money.format(known.reduce((sum, drop) => sum + drop.thenDivine!, 0))} />
                                <Figure label='The same drops today' value={money.format(known.reduce((sum, drop) => sum + drop.nowDivine!, 0))} />
                                {known.length < all.length && <Figure label='Not in these sums' value={formatWhole(all.length - known.length)} unit='without both prices' />}
                            </Figures>
                            <div className='table-scroll rate-body'><table className='ledger'>
                                <thead><tr><th>Item</th><th>Map</th><th className='r'>That day</th><th className='r'>Today</th><th><span className='sr-only'>Change</span></th></tr></thead>
                                <tbody>{all.slice(0, shown).map(drop => <DropRow key={String(drop.id)} drop={drop} runs={runs} money={money} />)}</tbody>
                            </table></div>
                            {all.length > shown && <p className='rate-body'><Button outlined label={`Show ${Math.min(step, all.length - shown)} more`} onClick={() => setShown(shown + step)} /></p>}
                        </Section>
                    );
                }}
            </QueryView>
            <QueryView result={rates} empty={<Section title='How often things drop'><Notice title='No logged maps yet'>Start logging above and play. Rates show up once 20 whole maps are logged, counted together, per strategy or per area.</Notice></Section>}>
                {all => <RateSection all={all} money={money} />}
            </QueryView>
            <MapsThatCount runs={runs} />
        </Page>
    );
};
