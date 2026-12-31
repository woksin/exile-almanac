import { formatWhole } from '../Ui/format';
import passiveData from './Data/passives.json';

const catalog: Readonly<Record<number, readonly string[] | undefined>> = passiveData;

/** Names from the bundled tree; not every patch has the same nodes. */
export const PassiveNames = ({ ids, added = false }: { ids: number[]; added?: boolean }) => {
    const named: string[] = [];
    const small = new Map<string, number>();
    let unknown = 0;
    for (const id of ids) {
        const [, name, kind] = catalog[id] ?? [];
        if (!name) unknown++;
        else if (kind === 'small') small.set(name, (small.get(name) ?? 0) + 1);
        else named.push(name);
    }
    const counts = [...small].map(([name, count]) => `${formatWhole(count)} ${added ? 'more ' : ''}${name}`);
    return <>{[...named.sort(), ...counts.sort(), unknown > 0 && `${formatWhole(unknown)} ${unknown === 1 ? 'passive' : 'passives'} the almanac does not know`].filter(Boolean).join(', ')}</>;
};
