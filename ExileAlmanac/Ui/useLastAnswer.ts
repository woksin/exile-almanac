import { useState } from 'react';

/** The latest answer that arrived, kept on screen while the next one is worked out. */
export const useLastAnswer = <T,>(answer: T | undefined) => {
    const [last, setLast] = useState(answer);
    if (answer !== undefined && answer !== last) setLast(answer);
    return answer ?? last;
};
