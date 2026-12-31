import { useEffect, useState } from 'react';

const pause = 250;

/** The value once typing has paused, so a question is not asked again for every key. */
export const useSettled = (value: string) => {
    const [settled, setSettled] = useState(value);
    useEffect(() => {
        const timer = window.setTimeout(() => setSettled(value), pause);
        return () => window.clearTimeout(timer);
    }, [value]);
    return settled;
};
