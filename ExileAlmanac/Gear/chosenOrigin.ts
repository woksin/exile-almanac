import type { Money } from '../Market/units';
import type { RealUnit } from '../Ui/PriceInput';
import { ItemOrigin } from './Keeping/ItemOrigin';

export interface ChosenOrigin { origin: ItemOrigin; craft: string; amount: string; unit: RealUnit }

export const notSaid: ChosenOrigin = { origin: ItemOrigin.unknown, craft: '', amount: '', unit: 'exalted' };

/** What the commands take, with only the parts that go with the origin. */
export const originValues = ({ origin, craft, amount, unit }: ChosenOrigin, money: Money) => ({
    origin, craft: origin === ItemOrigin.crafted ? craft : '', paidDivine: origin === ItemOrigin.bought ? money.toDivine(Number(amount || 0), unit) : 0
});
