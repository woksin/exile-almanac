import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import type { PriceLine } from '../../Market/Prices/Listing/Listing';
import { PriceWatches } from '../../Market/Watches/Listing/Listing';
import { WatchForm } from '../../Market/Watches/WatchForm';
import type { useMarket } from '../../Market/useMarket';
import { formatPercent, plural } from '../../Ui/format';
import { Figure, Figures, Section } from '../../Ui/Page';
import { Spark } from '../../Ui/Spark';

export const CopiedPrice = ({ line, count, market, onClose }: { line: PriceLine; count: number; market: ReturnType<typeof useMarket>; onClose: () => void }) => {
    const [watches] = PriceWatches.use();
    const [editing, setEditing] = useState(false);
    const [saved, setSaved] = useState(false);
    const { league, money } = market;
    const watching = watches.data?.filter(watch => watch.league === league && watch.itemId === line.id).length;
    return (
        <Section title='Currency exchange price' note='Changes are against the Divine Orb.'>
            <Figures>
                <Figure label='Now' value={money.format(line.divine)} />
                <Figure label='Since yesterday' value={formatPercent(line.dayChange)} />
                <Figure label='Since last week' value={formatPercent(line.weekChange)} />
                {count > 1 && <Figure label={`Stack worth (${count})`} value={money.format(line.divine * count)} />}
            </Figures>
            <Spark values={line.week} />
            {watching !== undefined && <p className='quiet'>{watching > 0 ? `${plural(watching, 'price watch', 'price watches')} for this item.` : 'Not on your watch list.'}</p>}
            <div className='bar'>
                <Link onClick={onClose} to={`/prices/${encodeURIComponent(line.id)}`}>Price history</Link>
                <Button outlined label='Watch this price' aria-expanded={editing} onClick={() => setEditing(!editing)} />
            </div>
            {editing && <WatchForm item={line} league={league} money={money} onWatched={() => { setEditing(false); setSaved(true); }} />}
            {saved && <p role='status' className='good'>Price watch saved.</p>}
        </Section>
    );
};
