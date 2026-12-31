import { lastHereKey } from '../../Today/SinceLastHere/lastHere';

/** Every visit starts the same: earlier choices are forgotten, and the player was away for two days. */
export const startMemory = (seen: number, since: number) => {
    Object.keys(localStorage).filter(key => /^(exile-)?almanac\./.test(key)).forEach(key => localStorage.removeItem(key));
    localStorage.setItem(lastHereKey, JSON.stringify({ seen, since }));
};
