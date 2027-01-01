import { useEffect, useState } from 'react';
import type { Command } from '@cratis/arc/commands';
import { failure } from '../../Ui/failure';

/** Asks a read-only command for an answer to this copy, dropping any reply after the copy changes. */
export const useCopyAnswer = <T,>(create: () => Command<{ text?: string }, T>, text: string, revision?: unknown) => {
    const [result, setResult] = useState<{ answer?: T; message: string }>();
    useEffect(() => {
        let current = true;
        const command = create();
        void Object.assign(command, { text }).execute().then(reply => {
            if (current) setResult({ answer: reply.isSuccess ? reply.response : undefined, message: failure(reply) });
        }).catch(() => { if (current) setResult({ message: 'This item could not be checked. Try pasting it again.' }); });
        return () => { current = false; };
    }, [create, text, revision]);
    return result;
};
