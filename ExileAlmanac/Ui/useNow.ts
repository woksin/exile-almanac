import { useEffect, useState } from 'react';

/** The current time, again every interval, for durations that keep running. */
export const useNow = (intervalMilliseconds = 15000) => {
    const [now, setNow] = useState(() => Date.now());
    useEffect(() => {
        const timer = setInterval(() => setNow(Date.now()), intervalMilliseconds);
        return () => clearInterval(timer);
    }, [intervalMilliseconds]);
    return now;
};
