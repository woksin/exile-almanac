import { PriceDirection } from '../../Market/Watches/PriceDirection';
import type { Money } from '../../Market/units';
import { formatAmount, formatDate } from '../../Ui/format';
import { CapsuleKey } from './CapsuleKey';
import type { CapsuleLock } from './CapsuleLock';

export const divineOrb = 'CurrencyModValues';

/** A price as capsules keep it: Divine Orbs, except for the Divine Orb itself, which is counted in Exalted Orbs. */
export const formatQuote = (itemId: string, price: number, money: Money) => itemId === divineOrb ? `${formatAmount(price)} ex` : money.format(price);

/** What a capsule waits for, to follow "Opens". */
export const describeLock = (lock: CapsuleLock, money: Money) => {
    switch (lock.key) {
        case CapsuleKey.date: return lock.opensAt ? `on ${formatDate(lock.opensAt)}` : 'on a date';
        case CapsuleKey.level: return `when ${lock.character} reaches level ${lock.level}`;
        case CapsuleKey.price: return `when ${lock.itemName} costs ${lock.direction === PriceDirection.atMost ? 'at most' : 'at least'} ${formatQuote(lock.itemId, lock.price, money)}`;
        default: return 'at a time that is not known';
    }
};
