import { categoryLabel } from '../Market/categories';
import { FoundKind } from './Matching/FoundKind';
import type { FoundThing } from './Matching/Matching';
import type { FoundPage } from './pages';

export interface Result { id: string; kind: string; name: string; detail: string; to: string }

/** Opens the item dialog where the player is, so it leads to no page. */
export const lookAtItem: Result = { id: 'look-at-item', kind: 'Action', name: 'Look at an item', detail: 'Paste a copied item', to: '' };

export const fromPage = (page: FoundPage): Result => ({ id: `page-${page.path}`, kind: 'Page', name: page.label, detail: page.group, to: page.path });

const area = (thing: FoundThing) => {
    if (thing.detail === 'Map') return { kind: 'Map', detail: '', to: `/maps?map=${encodeURIComponent(thing.name)}` };
    if (thing.detail === 'Campaign') return { kind: 'Area', detail: 'Campaign', to: '/campaign' };
    return { kind: 'Area', detail: 'Last session there', to: `/sessions/${thing.key}` };
};

const described = (thing: FoundThing): Omit<Result, 'id' | 'name'> => {
    switch (thing.kind) {
        case FoundKind.character: return { kind: 'Character', detail: thing.detail, to: `/characters/${encodeURIComponent(thing.key)}` };
        case FoundKind.area: return area(thing);
        case FoundKind.goods: return { kind: 'Price', detail: categoryLabel(thing.detail), to: `/prices/${encodeURIComponent(thing.key)}` };
        case FoundKind.item: return { kind: 'Notebook item', detail: thing.detail === thing.name ? '' : thing.detail, to: `/items?search=${encodeURIComponent(thing.key)}` };
        default: return { kind: 'Session', detail: `Started ${thing.detail}`, to: `/sessions/${thing.key}` };
    }
};

export const fromThing = (thing: FoundThing): Result => ({ id: `${thing.kind}-${thing.key}-${thing.name}`, name: thing.name, ...described(thing) });
