import { useCallback, useSyncExternalStore } from 'react';
import { formatAmount } from '../Ui/format';
import type { PriceLine } from './Prices/Listing/Listing';

export type Unit = 'auto' | 'divine' | 'exalted' | 'chaos';

const key = 'almanac.unit';
const listeners = new Set<() => void>();
const names: Record<Exclude<Unit, 'auto'>, string> = { divine: 'div', exalted: 'ex', chaos: 'chaos' };

export const useUnit = (): [Unit, (unit: Unit) => void] => {
    const unit = useSyncExternalStore(
        listener => { listeners.add(listener); return () => listeners.delete(listener); },
        () => (localStorage.getItem(key) as Unit | null) ?? 'auto');
    const choose = useCallback((next: Unit) => { localStorage.setItem(key, next); listeners.forEach(listener => listener()); }, []);
    return [unit, choose];
};

export interface Money { format: (divine: number) => string; toDivine: (amount: number, unit: Exclude<Unit, 'auto'>) => number; inUnit: (divine: number, unit: Exclude<Unit, 'auto'>) => number }

/** Shows prices in the chosen unit. "Auto" uses Divine Orbs from one upwards and Exalted Orbs below. */
export const moneyFrom = (lines: Pick<PriceLine, 'id' | 'divine'>[] | undefined, unit: Unit): Money => {
    const worth = { divine: 1, exalted: lines?.find(line => line.id === 'CurrencyAddModToRare')?.divine ?? 0, chaos: lines?.find(line => line.id === 'CurrencyRerollRare')?.divine ?? 0 };
    const inUnit = (divine: number, target: Exclude<Unit, 'auto'>) => worth[target] > 0 ? divine / worth[target] : divine;
    return {
        inUnit,
        toDivine: (amount, from) => amount * (worth[from] || 1),
        format: divine => {
            const wanted = unit === 'auto' ? (Math.abs(divine) >= 1 || worth.exalted === 0 ? 'divine' : 'exalted') : unit;
            const shown = worth[wanted] > 0 ? wanted : 'divine';
            return `${formatAmount(inUnit(divine, shown)).replace('-', '−')} ${names[shown]}`;
        }
    };
};
