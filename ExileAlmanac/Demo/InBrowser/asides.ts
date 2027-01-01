import { useSyncExternalStore } from 'react';

export const lookAround = 'This is only a look around. Run the almanac to keep something.';
/** Said where the almanac would have read an item the player pasted. */
export const onlySamples = 'This demo can only look at the items it came with. Run the almanac to paste your own.';
const notCaptured = 'This demo holds only a part of the play, and what you asked for is not in it. The page may look empty.';

// Said about one page, and gone when another page is opened.
let said: { text: string; path: string } | undefined;
const listeners = new Set<() => void>();
const tell = () => listeners.forEach(listener => listener());

const say = (text: string) => {
    said = { text, path: window.location.pathname };
    tell();
};

export const sayNotCaptured = () => say(notCaptured);
export const sayLookAround = () => say(lookAround);

const subscribe = (listener: () => void) => {
    listeners.add(listener);
    // A link has changed the address when its click gets here.
    window.addEventListener('click', listener);
    window.addEventListener('popstate', listener);
    return () => {
        listeners.delete(listener);
        window.removeEventListener('click', listener);
        window.removeEventListener('popstate', listener);
    };
};

export const useAside = () => useSyncExternalStore(subscribe, () => said?.path === window.location.pathname ? said.text : '');
