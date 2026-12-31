import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { formatDateTime } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import type { Money } from '../units';
import { DropPriceWatch } from './Dropping/Dropping';
import { type PriceWatch, PriceWatches } from './Listing/Listing';
import { PriceDirection } from './PriceDirection';

const Drop = ({ watch }: { watch: PriceWatch }) => {
    const [command] = DropPriceWatch.use({ watchId: watch.id });
    return <Button size='small' variant='ghost' tone='neutral' label={watch.reachedAt ? 'Clear' : 'Stop waiting'} aria-label={`${watch.reachedAt ? 'Clear' : 'Stop waiting for'} ${watch.itemName}`} onClick={() => void command.execute()} />;
};

export const WatchList = ({ money, itemId }: { money: Money; itemId?: string }) => {
    const [watches] = PriceWatches.use();
    const rows = (watches.data ?? []).filter(watch => itemId === undefined || watch.itemId === itemId);
    if (rows.length === 0) return null;
    return (
        <Section title='Prices you are waiting for'>
            <div className='table-scroll'><table className='ledger'><tbody>
                {rows.map(watch => (
                    <tr key={String(watch.id)}>
                        <td><Link to={`/prices/${encodeURIComponent(watch.itemId)}`}>{watch.itemName}</Link></td>
                        <td>{watch.direction === PriceDirection.atMost ? 'at most' : 'at least'} {money.format(watch.divine)}</td>
                        <td className={watch.reachedAt ? 'good' : 'quiet'}>{watch.reachedAt ? `Reached ${formatDateTime(watch.reachedAt)} at ${money.format(watch.reachedDivine)}` : 'Not yet'}</td>
                        <td className='r'><Drop watch={watch} /></td>
                    </tr>
                ))}
            </tbody></table></div>
        </Section>
    );
};
