import { PriceInput } from '../Ui/PriceInput';
import { CraftState } from '../Workbench/Crafts/Listing/CraftState';
import { CraftsInLeague } from '../Workbench/Crafts/Listing/Listing';
import type { ChosenOrigin } from './chosenOrigin';
import { ItemOrigin } from './Keeping/ItemOrigin';

interface OriginFieldsProps { id: string; league: string; chosen: ChosenOrigin; onChange: (chosen: ChosenOrigin) => void }

/** Where an item came from, with the price or the craft that goes with it. */
export const OriginFields = ({ id, league, chosen, onChange }: OriginFieldsProps) => {
    const [crafts] = CraftsInLeague.use({ league });
    return (
        <>
            <div className='field'>
                <label htmlFor={`${id}-origin`}>Where it came from</label>
                <select id={`${id}-origin`} className='plain' value={chosen.origin} onChange={event => onChange({ ...chosen, origin: Number(event.target.value) })}>
                    <option value={ItemOrigin.unknown}>Not said</option><option value={ItemOrigin.dropped}>Dropped</option><option value={ItemOrigin.crafted}>Crafted</option>
                    <option value={ItemOrigin.bought}>Bought</option><option value={ItemOrigin.reward}>A reward</option>
                </select>
            </div>
            {chosen.origin === ItemOrigin.bought && <PriceInput id={`${id}-price`} label='What you paid' amount={chosen.amount} unit={chosen.unit} optional onAmount={amount => onChange({ ...chosen, amount })} onUnit={unit => onChange({ ...chosen, unit })} />}
            {chosen.origin === ItemOrigin.crafted && (
                <div className='field'>
                    <label htmlFor={`${id}-craft`}>From which craft (optional)</label>
                    <select id={`${id}-craft`} className='plain' value={chosen.craft} onChange={event => onChange({ ...chosen, craft: event.target.value })}>
                        <option value=''>Not one of these</option>
                        {(crafts.data ?? []).map(one => <option key={String(one.id)} value={String(one.id)}>{one.goal}{one.state === CraftState.underway ? ' (underway)' : ''}</option>)}
                    </select>
                </div>
            )}
        </>
    );
};
