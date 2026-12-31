import { type Unit, useUnit } from './units';

export const UnitPicker = () => {
    const [unit, choose] = useUnit();
    return (
        <div className='field'>
            <label htmlFor='unit'>Show prices in</label>
            <select id='unit' className='plain' value={unit} onChange={event => choose(event.target.value as Unit)}>
                <option value='auto'>Divine or exalted</option>
                <option value='divine'>Divine Orbs</option>
                <option value='exalted'>Exalted Orbs</option>
                <option value='chaos'>Chaos Orbs</option>
            </select>
        </div>
    );
};
