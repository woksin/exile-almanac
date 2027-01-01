import { Guid } from '@cratis/fundamentals';
import type { Money } from '../Market/units';
import { originValues, type ChosenOrigin } from './chosenOrigin';
import type { KeepItem } from './Keeping/Keeping';

/** Records a copy with the optional details from OriginFields and returns the identity to wear. */
export const keepCopiedItem = async (command: KeepItem, text: string, league: string, chosen: ChosenOrigin, money: Money, note = '') => {
    const itemId = Guid.create();
    const result = await Object.assign(command, { itemId, text, league, note, ...originValues(chosen, money) }).execute();
    return { itemId, result };
};
