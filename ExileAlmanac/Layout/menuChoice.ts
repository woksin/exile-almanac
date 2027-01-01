import { useCallback, useMemo, useSyncExternalStore } from 'react';
import { navigation, type NavigationGroup } from './navigation';

/** Where a page stands in the menu of this browser. Every page can always be opened from All pages and Find. */
export type Place = 'top' | 'listed' | 'hidden';

/** The page where the menu is arranged, which therefore always stays in it. */
export const allPages = '/pages';

const key = 'exile-almanac.menu';
const listeners = new Set<() => void>();
const read = () => localStorage.getItem(key) ?? '{}';

const parse = (stored: string): Record<string, Place> => {
    try {
        const places: unknown = JSON.parse(stored);
        return typeof places === 'object' && places !== null && !Array.isArray(places) ? places as Record<string, Place> : {};
    } catch {
        return {};
    }
};

export const useMenuChoice = () => {
    const stored = useSyncExternalStore(listener => { listeners.add(listener); return () => listeners.delete(listener); }, read);
    const places = useMemo(() => parse(stored), [stored]);
    const write = (next: Record<string, Place>) => { localStorage.setItem(key, JSON.stringify(next)); listeners.forEach(listener => listener()); };
    const put = useCallback((path: string, place: Place) => {
        const { [path]: _, ...others } = parse(read());
        write(place === 'listed' ? others : { ...others, [path]: place });
    }, []);
    const reset = useCallback(() => write({}), []);
    return { places, put, reset };
};

/** The menu as the player arranged it: the pages put at the top first, in the order they were put there. */
export const arrange = (places: Record<string, Place>): NavigationGroup[] => {
    const all = navigation.flatMap(group => group.items);
    const top = Object.keys(places).filter(path => places[path] === 'top').flatMap(path => all.filter(item => item.path === path));
    return [
        { title: 'At the top', items: top },
        ...navigation.map(group => ({ ...group, items: group.items.filter(item => item.path === allPages || !['top', 'hidden'].includes(places[item.path])) }))
    ].filter(group => group.items.length > 0);
};
