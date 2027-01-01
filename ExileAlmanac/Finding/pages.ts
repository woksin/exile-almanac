import { navigation } from '../Layout/navigation';

export interface FoundPage { path: string; label: string; group: string }

export const pages: FoundPage[] = navigation.flatMap(group => group.items.map(item => ({ ...item, group: group.title })));

/** Other words a player might type when looking for a page. */
const words: Record<string, string[]> = {
    '/': ['home', 'start', 'dashboard'],
    '/sessions': ['history', 'play time', 'played'],
    '/characters': ['levels', 'class', 'my characters'],
    '/campaign': ['acts', 'story', 'splits'],
    '/rewards': ['permanent', 'quest rewards', 'passive points', 'checklist'],
    '/plan': ['time', 'goals', 'tonight', 'to do'],
    '/levelling': ['next area', 'alt', 'area notes', 'leveling'],
    '/builds': ['path of building', 'pob', 'passive tree', 'skills'],
    '/follow': ['build guide', 'path of building', 'pob', 'stage', 'next passive', 'gems', 'gear'],
    '/drops': ['loot', 'drop rate', 'luck', 'rates'],
    '/maps': ['atlas', 'runs', 'strategies'],
    '/waystones': ['map', 'modifiers', 'rules', 'avoid', 'paste'],
    '/bosses': ['pinnacle', 'boss tries', 'attempts', 'first win', 'arena'],
    '/deaths': ['died', 'rip', 'killed'],
    '/prices': ['currency', 'market', 'value', 'divine', 'exalt', 'watches'],
    '/exchange': ['currency exchange', 'trade', 'flip', 'volume'],
    '/worth': ['net worth', 'stash', 'wealth', 'count'],
    '/hours': ['per hour', 'profit', 'income', 'earned', 'divines per hour'],
    '/sales': ['sold', 'selling', 'listings', 'offers'],
    '/guess': ['game', 'quiz', 'learn prices', 'worth more', 'practice'],
    '/goals': ['goal', 'savings', 'save for', 'target', 'afford', 'pace'],
    '/items': ['notebook', 'saved items', 'compare'],
    '/gear': ['equipment', 'resistances', 'worn', 'slots'],
    '/gear/mix': ['swap gear', 'resistance goals', 'mix equipment'],
    '/wanted': ['wish', 'upgrade', 'wanted gear', 'item modifiers'],
    '/crafts': ['crafting', 'projects', 'craft planner', 'craft cost'],
    '/chances': ['odds', 'probability', 'luck', 'how many tries', 'calculator'],
    '/modifiers': ['tiers', 'affixes', 'prefixes', 'suffixes', 'mods', 'rolls', 'item level', 'base'],
    '/searches': ['trade search', 'regex', 'stash search'],
    '/filter': ['loot filter', 'drops'],
    '/look-back': ['compare', 'usual', 'reflect', 'something to try', 'thoughts'],
    '/league': ['season', 'recap', 'summary'],
    '/then-and-now': ['compare', 'last league', 'same point'],
    '/capsules': ['snapshot', 'memories'],
    '/weeks': ['weekly', 'recap'],
    '/hindsight': ['regret', 'what if', 'sold too early'],
    '/explorer': ['events', 'data', 'pivot', 'charts'],
    '/log': ['client.txt', 'import', 'log file', 'settings'],
    '/ask': ['ai', 'mcp', 'claude', 'chatgpt', 'assistant'],
    '/now': ['obs', 'overlay', 'stream', 'tablet', 'phone'],
    '/keeping': ['backup', 'export', 'delete', 'privacy'],
    '/pages': ['menu', 'hide', 'pin', 'overview', 'site map', 'help']
};

// The same rule as Ranking.cs: starts with, then a word starts with, then contains.
const rankOf = (name: string, typed: string) => {
    const lower = name.toLowerCase();
    let found = lower.indexOf(typed);
    if (found <= 0) return found === 0 ? 0 : 3;
    for (; found >= 0; found = lower.indexOf(typed, found + 1)) {
        if (!/[\p{L}\p{N}]/u.test(lower[found - 1])) return 1;
    }
    return 2;
};

const nearest = (names: string[], typed: string) => Math.min(...names.map(name => rankOf(name, typed)));

const itemWords = ['look at an item', 'item', 'paste', 'copied'];

/** Whether what was typed asks for looking at a copied item. */
export const asksForItem = (text: string) => text.trim().length > 2 && nearest(itemWords, text.trim().toLowerCase()) < 2;

export const matchingPages = (text: string) => {
    const typed = text.trim().toLowerCase();
    if (!typed) return [];
    return pages
        .map(page => ({ page, rank: nearest([page.label, ...words[page.path] ?? []], typed) }))
        .filter(match => match.rank < 3)
        .sort((first, second) => first.rank - second.rank)
        .slice(0, 8)
        .map(match => match.page);
};

const storageKey = 'exile-almanac.pages-opened';
const remembered = 6;

const openedPaths = (): string[] => {
    try {
        const stored: unknown = JSON.parse(localStorage.getItem(storageKey) ?? '[]');
        return Array.isArray(stored) ? stored.filter((path): path is string => typeof path === 'string') : [];
    } catch {
        return [];
    }
};

export const rememberPage = (path: string) => {
    if (!pages.some(page => page.path === path)) return;
    try {
        localStorage.setItem(storageKey, JSON.stringify([path, ...openedPaths().filter(other => other !== path)].slice(0, remembered + 1)));
    } catch {
        // Without storage there is simply nothing to suggest.
    }
};

/** The pages last opened in this browser, newest first, leaving out the one being looked at. */
export const recentPages = (current: string) =>
    openedPaths().filter(path => path !== current).slice(0, remembered).flatMap(path => pages.filter(page => page.path === path));
