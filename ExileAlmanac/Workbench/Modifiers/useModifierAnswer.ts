import { useEffect, useState } from 'react';
import { ReadItemModifiers } from './ModifierQueries';
import type { ModifierAnswer } from './Modifiers';

/** Reads the current copy, never presenting an answer that belongs to a previous paste. */
export const useModifierAnswer = (text: string) => {
    const [read] = ReadItemModifiers.use();
    const [result, setResult] = useState<{ text: string; answer?: ModifierAnswer }>();
    useEffect(() => {
        if (!text.trim()) return;
        let current = true;
        const timeout = window.setTimeout(() => {
            void Object.assign(read, { text }).execute().then(answer => {
                if (current) setResult({ text, answer: answer.isSuccess ? answer.response : undefined });
            }).catch(() => { if (current) setResult({ text }); });
        }, 200);
        return () => { current = false; window.clearTimeout(timeout); };
    }, [read, text]);
    return result?.text === text ? result : undefined;
};
