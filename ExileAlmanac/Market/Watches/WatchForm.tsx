import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { formatAmount } from '../../Ui/format';
import type { PriceLine } from '../Prices/Listing/Listing';
import type { Money, Unit } from '../units';
import { PriceDirection } from './PriceDirection';
import { SetPriceWatch } from './Setting/Setting';

type RealUnit = Exclude<Unit, 'auto'>;
export const watchUnits: [RealUnit, string][] = [['divine', 'Divine Orbs'], ['exalted', 'Exalted Orbs'], ['chaos', 'Chaos Orbs']];

export const WatchForm = ({ item, league, money, onWatched }: { item: Pick<PriceLine, 'id' | 'name' | 'divine'>; league: string; money: Money; onWatched?: () => void }) => {
    const startUnit: RealUnit = item.divine >= 1 ? 'divine' : 'exalted';
    const [direction, setDirection] = useState(PriceDirection.atMost);
    const [unit, setUnit] = useState<RealUnit>(startUnit);
    const [amount, setAmount] = useState('');
    const [message, setMessage] = useState('');
    const [command] = SetPriceWatch.use();
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        Object.assign(command, { watchId: Guid.create(), league, itemId: item.id, itemName: item.name, direction, divine: money.toDivine(Number(amount), unit) });
        const result = await command.execute();
        setMessage(result.isSuccess ? '' : result.validationResults[0]?.message ?? 'The watch could not be saved. Try again.');
        if (result.isSuccess) { setAmount(''); onWatched?.(); }
    };
    return (
        <form className='bar' onSubmit={event => void submit(event)}>
            <div className='field'><label htmlFor='watch-direction'>Tell me when it costs</label><select id='watch-direction' className='plain' value={direction} onChange={event => setDirection(Number(event.target.value))}><option value={PriceDirection.atMost}>at most</option><option value={PriceDirection.atLeast}>at least</option></select></div>
            <div className='field'><label htmlFor='watch-amount'>Price</label><input id='watch-amount' className='plain' type='number' min='0' step='any' required value={amount} placeholder={formatAmount(money.inUnit(item.divine, startUnit))} onChange={event => setAmount(event.target.value)} style={{ width: '9rem' }} /></div>
            <div className='field'><label htmlFor='watch-unit'>Currency</label><select id='watch-unit' className='plain' value={unit} onChange={event => setUnit(event.target.value as RealUnit)}>{watchUnits.map(([id, label]) => <option key={id} value={id}>{label}</option>)}</select></div>
            <Button type='submit' label='Watch this price' />
            {message && <p role='alert' className='bad'>{message}</p>}
        </form>
    );
};
