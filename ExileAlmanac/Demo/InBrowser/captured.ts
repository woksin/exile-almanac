import type { PatchResults } from '../../Builds/PatchChanges/PatchChanges';
import type { FoundThing } from '../../Finding/Matching/Matching';
import type { KeptItem } from '../../Gear/Notebook/Notebook';
import type { RollableModifier } from '../../Workbench/Modifiers/RollableModifier';
import { onlySamples, sayNotCaptured } from './asides';

// What demo/web/capture.mjs wrote: the answers of every query, by its arguments. '*' is the answer about something unknown.
type Answers = Record<string, unknown>;
/** The arguments that have a file of their own, in the order of the files, or null when all answers are in one. */
type Index = Record<string, string[] | null>;

const unknown = '*';
const loaded = new Map<string, Promise<unknown>>();

const load = <T>(file: string): Promise<T> => {
    const known = loaded.get(file);
    if (known) return known as Promise<T>;
    const loading = fetch(`${import.meta.env.BASE_URL}data/${file}`).then(response => {
        if (!response.ok) throw new Error(`${file} answered ${response.status}`);
        return response.json() as Promise<T>;
    });
    loaded.set(file, loading);
    // A lost connection is worth another try the next time a page asks.
    loading.catch(() => loaded.delete(file));
    return loading;
};

/** Must give the same text as keyOf in demo/web/capture.mjs. */
const keyOf = (parameters: URLSearchParams) =>
    [...parameters].filter(([, value]) => value !== '').map(pair => pair.join('=')).sort().join('&');

const answersOf = async (route: string, key: string): Promise<Answers> => {
    const index = await load<Index>('index.json');
    if (!(route in index)) return {};
    const name = route.replaceAll('/', '.');
    const keys = index[route];
    if (!keys) return load<Answers>(`${name}.json`);
    const position = keys.includes(key) ? keys.indexOf(key) : keys.indexOf(unknown);
    return position < 0 ? {} : load<Answers>(`${name}/${position}.json`);
};

const words = (text: string | null) => (text ?? '').toLowerCase().split(/\s+/).filter(word => word !== '');
const hasAll = (text: string, sought: string[]) => sought.every(word => text.toLowerCase().includes(word));

/** What the almanac answered when it was asked to read this copied item, or undefined when it never was. */
export const answerToCopy = async (route: string, text: string) => (await answersOf(route, text))[text];

const mostPerKind = 6;
const captureDay = 86400;

const matching = (things: FoundThing[], parameters: URLSearchParams) => {
    const sought = words(parameters.get('text'));
    const found = sought.length ? things.filter(thing => hasAll(thing.name, sought)) : [];
    return found.filter((thing, position) => found.slice(0, position).filter(other => other.kind === thing.kind).length < mostPerKind);
};

const inNotebook = (items: KeptItem[], parameters: URLSearchParams) => {
    const modifier = words(parameters.get('mod'));
    const least = Number(parameters.get('atLeast') ?? 0);
    return items.filter(item => hasAll(`${item.text} ${item.note}`, words(parameters.get('search')))
        && (!modifier.length || item.text.split('\n').some(line => hasAll(line, modifier) && Number(/\d+(\.\d+)?/.exec(line)?.[0] ?? 0) >= least)));
};

/** Days are chosen in the time zone of whoever looks, and were captured in another: take the captured day closest to it. */
const closestDay = async (route: string, parameters: URLSearchParams) => {
    const keys = (await load<Index>('index.json'))[route] ?? [];
    for (const name of ['recentSince', 'leagueStart']) {
        const wanted = Number(parameters.get(name));
        if (!wanted) continue;
        const day = keys.map(key => Number(new URLSearchParams(key).get(name))).find(at => at && Math.abs(at - wanted) <= captureDay / 2);
        if (day) parameters.set(name, String(day));
    }
};

const lookBack = 'recap/looking-back/comparing/recent-against-usual';
const priceRound = 'market/guessing/drawing/draw-price-round';
const capturedRounds = 6;

/** Searches in an answer that was captured whole. */
const searches: Record<string, (data: unknown, sought: string[]) => unknown> = {
    'workbench/modifiers/modifier-families': (data, sought) => (data as RollableModifier[]).filter(modifier => hasAll(modifier.words, sought)),
    'builds/patch-changes/changes-in-patch': (data, sought) => (data as PatchResults[]).map(patch => ({
        ...patch, changes: patch.changes.filter(change => hasAll(Object.values(change).flat().join(' '), sought))
    }))
};

/** Questions the server would have worked out, in the shape its page shows a problem in. */
const calculations: Record<string, { data: unknown; failed: boolean }> = {
    'gear/trying/try-item': { data: { stats: [], problem: onlySamples }, failed: false },
    // Without an answer these pages say themselves that no estimate can be made.
    'journal/plans/foreseeing/preview-of-plan': { data: [], failed: true },
    'workbench/crafts/costs/cost-of-steps': { data: {}, failed: true }
};

export const answerTo = async (route: string, parameters: URLSearchParams): Promise<{ data: unknown; failed: boolean }> => {
    const asked = new URLSearchParams(parameters);
    if (route === 'finding/matching/matching-things') return { data: matching((await answersOf(route, unknown))[unknown] as FoundThing[], asked), failed: false };
    if (route === 'gear/notebook/items-in-notebook') return { data: inNotebook((await answersOf(route, ''))[''] as KeptItem[], asked), failed: false };
    if (route === lookBack) await closestDay(route, asked);
    if (route === priceRound) asked.set('seed', String(Number(asked.get('seed')) % capturedRounds));

    const sought = route in searches ? words(asked.get('search')) : [];
    if (sought.length) asked.delete('search');

    const key = keyOf(asked);
    const answers = await answersOf(route, key);
    if (key in answers) {
        const data = answers[key];
        if (sought.length) return { data: searches[route](data, sought), failed: false };
        // The page waits for the round with the number it asked for.
        return { data: route === priceRound ? { ...data as object, seed: Number(parameters.get('seed')) } : data, failed: false };
    }
    if (route in calculations) return calculations[route];
    // Pages ask with an empty league or id until the first answers are in.
    if ([...parameters.values()].every(value => value !== '')) sayNotCaptured();
    return { data: answers[unknown] ?? null, failed: false };
};
