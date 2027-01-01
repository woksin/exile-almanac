// Writes the invented play shown by the demo in the browser.
//
//   node demo/web/capture.mjs [http://localhost:5090]
//
// It reads a RUNNING demo almanac (Almanac__Demo=true, finished writing) with GET requests and the commands that only
// read a copied item, and replaces demo/web/public/data and demo/web/captured.json. What a page asks is kept under its route and its arguments,
// for the arguments the pages link to. Read by ExileAlmanac/Demo/InBrowser/captured.ts.
//
// Left out to stay small: decimals after six digits, every second hour of a price's last day, who paid what for all
// but the most traded items, and all but the largest payments for those.
import { mkdirSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { homedir, hostname, userInfo } from 'node:os';
import { samples } from '../../ExileAlmanac/Demo/InBrowser/samples.ts';

const server = process.argv[2] ?? 'http://localhost:5090';
const folder = new URL('./public/data/', import.meta.url);
const source = new URL('../../ExileAlmanac/', import.meta.url);
const mostPayments = 8;
const mostTraded = 250;
const mostTogether = 150_000;
const day = 86400;
const at = Date.now();

/** Every query the pages have, read from the generated clients. */
const routes = readdirSync(source, { recursive: true })
    .filter(file => file.endsWith('.ts') && !file.includes('node_modules'))
    .flatMap(file => readFileSync(new URL(file.replaceAll('\\', '/'), source), 'utf8').split('\nexport '))
    .filter(text => /^class \w+ extends (Observable)?QueryFor</.test(text))
    .map(text => ({ route: /route: string = '\/api\/([^']+)'/.exec(text)[1], plain: !text.includes('new ParameterDescriptor(') }));

const answers = new Map();

/** Must give the same text as keyOf in ExileAlmanac/Demo/InBrowser/captured.ts. */
const keyOf = parameters => [...parameters].filter(([, value]) => value !== '').map(pair => pair.join('=')).sort().join('&');

const parametersOf = args => new URLSearchParams(Object.entries(args).flatMap(([name, value]) => [value].flat().map(one => [name, String(one)])));

const ask = async (route, args = {}) => {
    const parameters = parametersOf(args);
    const response = await fetch(`${server}/api/${route}?${parameters}${parameters.size ? '&' : ''}waitForFirstResult=true`);
    const result = await response.json();
    if (!response.ok || !result.isSuccess) throw new Error(`${route}?${parameters} answered ${response.status}: ${JSON.stringify(result).slice(0, 300)}`);
    return result.data;
};

const keep = (route, key, data) => {
    if (!answers.has(route)) answers.set(route, {});
    answers.get(route)[key] = data;
    return data;
};

const capture = async (route, args = {}) => keep(route, keyOf(parametersOf(args)), await ask(route, args));

/** What the almanac says about something it does not know: the page's own empty state. */
const captureUnknown = async (route, args) => keep(route, '*', await ask(route, args));

/** Asks a command that only reads a copied item. Kept by the item's text. */
const captureCopy = async (route, text, args = {}) => {
    const response = await fetch(`${server}/api/${route}`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ text, ...args }) });
    const result = await response.json();
    if (!response.ok || !result.isSuccess) throw new Error(`${route} answered ${response.status}: ${JSON.stringify(result).slice(0, 300)}`);
    return keep(route, text, result.response ?? null);
};

const each = async (values, work) => {
    const waiting = [...values];
    await Promise.all(Array.from({ length: 6 }, async () => { while (waiting.length) await work(waiting.shift()); }));
};

const nobody = 'nobody-here';
const noId = '00000000-0000-0000-0000-000000000001';

// This one is a calculation the C# compiler sees as a query; no page asks for it.
const notAsked = ['builds/tree-plans/progress/of'];
await each(routes.filter(({ route, plain }) => plain && !notAsked.includes(route)), ({ route }) => capture(route));
const plain = route => answers.get(route)[''];

if (!plain('demo/showing/current-shown-play').invented) throw new Error(`${server} is not a demo almanac. Only invented play may be captured.`);
if (plain('demo/showing/current-shown-play').step !== 0) throw new Error('The demo is still being written. Wait until the line at the top of its pages says it is done.');

const { league } = plain('market/leagues/current-price-source');
const sessions = plain('journal/sessions/listing/all-sessions');
const characters = plain('journal/characters/listing/my-characters').map(character => character.id);

const perSession = ['journal/sessions/listing/visits-in-session', 'atlas/bests/in-session/new-bests-in-session'];
await each(perSession, route => captureUnknown(route, { sessionId: noId }));
await each(sessions, async ({ id }) => {
    for (const route of perSession) await capture(route, { sessionId: id });
    await capture('journal/sessions/debrief/debrief-for-session', { sessionId: id, league });
});
await captureUnknown('journal/sessions/debrief/debrief-for-session', { sessionId: noId, league });
await each(plain('recap/weeks/all-weeks'), ({ id }) => capture('journal/sessions/debrief/debrief-for-week', { weekId: id, league }));
await captureUnknown('journal/sessions/debrief/debrief-for-week', { weekId: nobody, league });
await each([60, 120], count => capture('journal/sessions/ribbons/recent-ribbons', { sessions: count }));

const perLeague = routes.map(({ route }) => route).filter(route => /-in-league$|-in-hindsight$/.test(route));
await each(perLeague, async route => { await capture(route, { league }); await captureUnknown(route, { league: nobody }); });

const history = 'market/prices/listing/history-of-item';
const trade = 'market/exchange/trading/trade-of-item';
const goods = answers.get('market/prices/listing/prices-in-league')[`league=${league}`];
await captureUnknown(history, { league, itemId: nobody });
await captureUnknown(trade, { itemId: nobody });
await each(goods, async ({ id }) => {
    for (const known of await capture(history, { league, itemId: id })) {
        known.recent = known.recent.filter((_, hour) => (known.recent.length - 1 - hour) % 2 === 0);
    }
});
await each([...goods].sort((one, other) => other.volume - one.volume).slice(0, mostTraded), async ({ id }) => {
    for (const traded of await capture(trade, { itemId: id })) {
        traded.payments = traded.payments.sort((one, other) => other.divinePerHour - one.divinePerHour).slice(0, mostPayments);
    }
});
await each([0, 1, 2, 3, 4, 5], seed => capture('market/guessing/drawing/draw-price-round', { league, seed }));

await each(['builds/follow/progress/progress-of', 'builds/follow/equipment/gear-for-guide'], async route => {
    await captureUnknown(route, { character: nobody });
    await each(characters, character => capture(route, { character }));
});

const perCharacter = routes.map(({ route }) => route).filter(route => /-of-character$|planner-history-file$/.test(route));
await each(perCharacter, async route => {
    await captureUnknown(route, { character: nobody });
    for (const character of characters) await capture(route, { character });
});
// Everything with an id a version can be looked up by; the steps name the versions they compare.
const versions = new Set(perCharacter.flatMap(route => JSON.stringify(answers.get(route)).match(/[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}/g) ?? []));
await each(['builds/listing/whole-version', 'builds/playing/planner-version-file'], async route => {
    await captureUnknown(route, { version: noId });
    for (const version of versions) {
        const found = await ask(route, { version });
        if (found.length) keep(route, `version=${version}`, found);
    }
});

const midnight = new Date(Math.min(...sessions.map(session => Date.parse(session.startedAt))));
midnight.setHours(0, 0, 0, 0);
const days = [];
for (; midnight.getTime() < at; midnight.setDate(midnight.getDate() + 1)) days.push(midnight.getTime() / 1000);
const lookBack = 'recap/looking-back/comparing/recent-against-usual';
await each([0, ...days], recentSince => capture(lookBack, { recentSince, leagueStart: 0 }));
await each(days, leagueStart => capture(lookBack, { recentSince: 0, leagueStart }));
await captureUnknown(lookBack, { recentSince: Math.round(at / 1000) + day, leagueStart: 0 });
await capture('recap/story/story-of-league', { league, since: 0 });
await captureUnknown('recap/story/story-of-league', { league: nobody, since: Math.round(at / 1000) + day });

const sideBySide = 'recap/then-and-now/side-by-side';
const [{ choices }] = await capture(sideBySide, { first: 'default', second: 'default', clock: 'hours', leagueStart: 0 });
const starts = ['default', ...choices.map(choice => choice.id)];
await each(starts.flatMap(first => starts.flatMap(second => ['hours', 'days'].map(clock => ({ first, second, clock, leagueStart: 0 })))),
    args => capture(sideBySide, args));

const awaySince = at - 2 * day * 1000;
await capture('today/since-last-here/since-last-here', { league, since: awaySince });
keep('today/since-last-here/since-last-here', '*', []);

const notebook = 'gear/notebook/items-in-notebook';
const items = keep(notebook, 'atLeast=0', await capture(notebook));
await each(items.flatMap(one => items.filter(other => other !== one).map(other => ({ first: one.id, second: other.id }))),
    args => capture('gear/comparing/compare-items', args));

const wishFromItem = 'gear/wanted/starting/wish-from-item';
await captureUnknown(wishFromItem, { itemId: noId });
await each(items, ({ id }) => capture(wishFromItem, { itemId: id }));
await capture('gear/wanted/listing/wishes');
await capture('gear/wanted/listing/wishes', { openOnly: true });

const copies = new Map([...items.map(({ text }) => text), ...samples.map(({ text }) => text)].map(text => [text, undefined]));
await each(copies.keys(), async text => copies.set(text, await captureCopy('gear/looking-at', text, { readNotebook: true })));
const pool = 'workbench/modifiers/modifier-families';
/** The same questions as ModifierPoolView asks about what an item has room for. */
const capturePool = async ({ base, itemLevel, slots, possibleGroups, prefixGroupsToExclude, suffixGroupsToExclude }) => {
    if (!base || !slots) return;
    for (const [side, room, present] of [['prefix', slots.mostPrefixes, prefixGroupsToExclude], ['suffix', slots.mostSuffixes, suffixGroupsToExclude]]) {
        if (room > 0) await capture(pool, { baseId: base.id, itemLevel, side, present: present.join('|'), possible: possibleGroups.join('|'), search: '' });
    }
};
await each(copies, async ([text, { slots }]) => {
    if (text.startsWith('Item Class: Waystones')) await captureCopy('atlas/waystones/checking', text);
    if (!slots.length) return;
    await captureCopy('gear/wanted/checking', text);
    await capturePool(await captureCopy('workbench/modifiers', text));
    for (const character of characters) for (const slot of slots) await capture('gear/trying/try-item', { character, slot, text });
});
await captureUnknown('gear/mixing/mix-for', { character: nobody });
await each(characters, character => capture('gear/mixing/mix-for', { character }));

await captureUnknown('workbench/modifiers/modifiers-from-item', { itemId: noId });
await each(items, ({ id }) => capture('workbench/modifiers/modifiers-from-item', { itemId: id }));

await captureUnknown('builds/tree-from-log/tree-by-log', { character: nobody });
await each(characters, character => capture('builds/tree-from-log/tree-by-log', { character }));

const patchesOfVersion = 'builds/patch-changes/changes-to-version';
const patchesOfStep = 'builds/patch-changes/changes-to-logged-step';
const reports = [];
await captureUnknown(patchesOfVersion, { character: nobody, version: noId });
await captureUnknown(patchesOfStep, { character: nobody, step: 0 });
await each(characters, async character => {
    for (const version of versions) {
        const report = await ask(patchesOfVersion, { character, version });
        if (report.length) reports.push(...keep(patchesOfVersion, keyOf(parametersOf({ character, version })), report));
    }
    const [logged] = answers.get('builds/tree-from-log/tree-by-log')[keyOf(parametersOf({ character }))];
    for (const step of logged?.steps.keys() ?? []) reports.push(...await capture(patchesOfStep, { character, step }));
});
const patches = new Set(reports.flatMap(({ after, earlier }) => [...after, ...earlier]).map(({ commit }) => commit));
await each(patches, commit => capture('builds/patch-changes/changes-in-patch', { commit }));

// Finding is free text, so everything that can be found is asked for by its name and kept once.
const matching = 'finding/matching/matching-things';
const names = new Set([...characters, ...goods.map(item => item.name), ...items.map(({ item }) => item.name || item.base),
    ...plain('explorer/listing/explored-visits').map(visit => visit.areaName),
    ...sessions.map(({ startedAt }) => new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'long', year: 'numeric' }).format(new Date(startedAt)))]);
const things = new Map();
await each(names, async text => { for (const thing of await ask(matching, { text, league })) things.set(`${thing.kind} ${thing.key} ${thing.name}`, thing); });
keep(matching, '*', [...things.values()].sort((one, other) => one.kind - other.kind));

await each([1, 2, 5, 10, 20, 25, 50].flatMap(percent => [1, 10, 20, 50, 100].map(tries => ({ percent, tries, wanted: 1, got: 0 }))),
    args => capture('workbench/chances/working-out/work-out', args));
// The plan the form starts with.
await capture('journal/plans/foreseeing/preview-of-plan', { minutes: 60, steps: JSON.stringify([{ kind: 0, number: 5, strategyId: noId.replace(/1$/, '0'), text: '' }]) });

// Nothing about the machine the demo ran on.
const following = plain('journal/log-file/following/current-log-following');
following.path = 'C:\\Program Files (x86)\\Grinding Gear Games\\Path of Exile 2\\logs\\Client.txt';
plain('ask/connecting/find-assistant-bridge').path = '/path/to/ExileAlmanac.Mcp.dll';
keep('ask/answering/find-model-in-use', '', { name: '', destination: '', problem: 'This is only a look around. Run the almanac to ask about your own play.' });
// The demo in the browser has its own line at the top.
keep('demo/showing/current-shown-play', '', { invented: false, step: 0 });

const shorter = (_, value) => typeof value === 'number' && !Number.isInteger(value) ? Number(value.toPrecision(6)) : value;
const text = value => JSON.stringify(value, shorter);
const forbidden = ['/Users/', '/var/folders', '/Volumes', '/home/', homedir(), hostname(), userInfo().username].filter(Boolean);
const files = new Map();
const index = {};
for (const [route, kept] of [...answers].sort(([one], [other]) => one.localeCompare(other))) {
    const name = route.replaceAll('/', '.');
    const keys = Object.keys(kept).sort();
    const whole = text(Object.fromEntries(keys.map(key => [key, kept[key]])));
    // Small answers of one query travel together; large ones each get a file.
    if (keys.length === 1 || whole.length <= mostTogether) {
        files.set(`${name}.json`, whole);
        index[route] = null;
        continue;
    }
    index[route] = keys;
    keys.forEach((key, position) => files.set(`${name}/${position}.json`, text({ [key]: kept[key] })));
}
files.set('index.json', JSON.stringify(index));
for (const [file, content] of files) {
    const found = forbidden.find(secret => content.toLowerCase().includes(JSON.stringify(secret).slice(1, -1).toLowerCase()));
    if (found) throw new Error(`${file} holds "${found}". Nothing was written.`);
}
const missing = routes.map(({ route }) => route).filter(route => !answers.has(route));
rmSync(folder, { recursive: true, force: true });
for (const [file, content] of files) {
    mkdirSync(new URL('.', new URL(file, folder)), { recursive: true });
    writeFileSync(new URL(file, folder), content);
}
writeFileSync(new URL('./captured.json', import.meta.url), `${JSON.stringify({ at, awaySince }, null, 4)}\n`);
const size = [...files.values()].reduce((sum, content) => sum + Buffer.byteLength(content), 0);
console.log(`${files.size} files, ${(size / 1e6).toFixed(1)} MB. Not captured: ${missing.join(', ')}`);
