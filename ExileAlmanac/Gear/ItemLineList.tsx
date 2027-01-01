import { certainTier } from '../Workbench/Modifiers';
import type { ModifierAnswer } from '../Workbench/Modifiers/Modifiers';
import type { ItemLine } from './Reading/ItemReading';

/** Every line of an item, with the tier, roll and markers when they were copied. */
export const ItemLineList = ({ lines, answer }: { lines: ItemLine[]; answer?: ModifierAnswer }) => (
    <ul className='plain-list'>
        {lines.map((line, index) => {
            const tier = certainTier(answer, index);
            const details = [line.modifier, !tier && line.tier > 0 && `tier ${line.tier}`, !tier && line.roll && `rolls ${line.roll}`, line.marks].filter(Boolean).join(', ');
            return <li key={`${index}:${line.text}`} className='item-line'>{line.text}{details && <> <small>({details})</small></>}{tier && <> <small className='quiet'>{tier}</small></>}</li>;
        })}
    </ul>
);
