import { useSyncExternalStore } from 'react';

// Kept in this browser only. Opening a page is not something the almanac records.
export const lastHereKey = 'exile-almanac.last-here';
// Away this long, and the next look gets a new briefing. Shorter breaks are the same evening.
const longPause = 4 * 3600000;
const heartbeat = 60000;

interface Memory {
    /** When the almanac was last visible, in milliseconds. */
    seen: number;
    /** What the briefing counts from, until it is dismissed. */
    since?: number;
}

const listeners = new Set<() => void>();

const read = (): Memory | undefined => {
    try { return JSON.parse(localStorage.getItem(lastHereKey) ?? 'null') ?? undefined; }
    catch { return undefined; }
};

const write = (memory: Memory) => {
    localStorage.setItem(lastHereKey, JSON.stringify(memory));
    listeners.forEach(listener => listener());
};

const seeNow = () => {
    const now = Date.now();
    const memory = read();
    write({ seen: now, since: memory && now - memory.seen >= longPause ? memory.seen : memory?.since });
};

const subscribe = (listener: () => void) => {
    listeners.add(listener);
    window.addEventListener('storage', listener);
    return () => {
        listeners.delete(listener);
        window.removeEventListener('storage', listener);
    };
};

/** Notes while the almanac is visible, so that a long pause can be told apart from a reload. */
export const rememberVisits = () => {
    const whileVisible = () => { if (document.visibilityState === 'visible') seeNow(); };
    whileVisible();
    setInterval(whileVisible, heartbeat);
    // Becoming hidden counts too: it was visible up to this moment.
    document.addEventListener('visibilitychange', seeNow);
};

export const useLastHere = () => {
    const since = useSyncExternalStore(subscribe, () => read()?.since);
    const dismiss = () => write({ seen: Date.now() });
    return { since, dismiss };
};
