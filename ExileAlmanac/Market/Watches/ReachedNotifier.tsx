import { useEffect, useRef } from 'react';
import { toast } from '@cratis/components/Notifications';
import { useMarket } from '../useMarket';
import { PriceWatches } from './Listing/Listing';

/** Says so, on any page, when a watched price is reached while the almanac is open. */
export const ReachedNotifier = () => {
    const [watches] = PriceWatches.use();
    const { money } = useMarket();
    const seen = useRef<Set<string> | null>(null);
    useEffect(() => {
        if (watches.isPerforming) return;
        const reached = (watches.data ?? []).filter(watch => watch.reachedAt);
        if (seen.current) {
            for (const watch of reached.filter(candidate => !candidate.reachedInRestore && !seen.current!.has(String(candidate.id)))) toast.success({ title: `${watch.itemName} reached ${money.format(watch.reachedDivine)}`, duration: 10000 });
        }
        seen.current = new Set(reached.map(watch => String(watch.id)));
    }, [watches.data, watches.isPerforming, money]);
    return null;
};
