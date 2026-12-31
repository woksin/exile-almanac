import type { Unit } from '../Market/units';

export type RealUnit = Exclude<Unit, 'auto'>;

interface PriceInputProps { id: string; label: string; amount: string; unit: RealUnit; optional?: boolean; onAmount: (value: string) => void; onUnit: (value: RealUnit) => void }

/** An amount with its currency. */
export const PriceInput = ({ id, label, amount, unit, optional, onAmount, onUnit }: PriceInputProps) => (
    <>
        <div className='field'><label htmlFor={id}>{label}</label><input id={id} className='plain' type='number' min='0' step='any' required={!optional} value={amount} onChange={event => onAmount(event.target.value)} style={{ width: '8rem' }} /></div>
        <div className='field'><label htmlFor={`${id}-unit`}>Currency</label><select id={`${id}-unit`} className='plain' value={unit} onChange={event => onUnit(event.target.value as RealUnit)}><option value='divine'>Divine Orbs</option><option value='exalted'>Exalted Orbs</option><option value='chaos'>Chaos Orbs</option></select></div>
    </>
);
