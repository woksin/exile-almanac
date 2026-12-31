import type { ItemLine } from './Reading/ItemReading';

/** Every line of an item, with the tier, roll and markers when they were copied. */
export const ItemLineList = ({ lines }: { lines: ItemLine[] }) => (
    <ul className='plain-list'>
        {lines.map((line, index) => {
            const details = [line.modifier, line.tier > 0 && `tier ${line.tier}`, line.roll && `rolls ${line.roll}`, line.marks].filter(Boolean).join(', ');
            return <li key={`${index}:${line.text}`} className='item-line'>{line.text}{details && <> <small>({details})</small></>}</li>;
        })}
    </ul>
);
