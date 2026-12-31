import { useEffect } from 'react';
import { isCopiedItem } from './gearLabels';

/** Gives the items pasted anywhere on the page. Other text pasted in a field is left to that field. */
export const usePastedText = (onItem: (text: string) => void, onOther: () => void) => {
    useEffect(() => {
        const paste = (event: ClipboardEvent) => {
            const text = event.clipboardData?.getData('text') ?? '';
            if (isCopiedItem(text)) {
                event.preventDefault();
                onItem(text);
            } else if (!(event.target instanceof HTMLInputElement || event.target instanceof HTMLTextAreaElement)) {
                onOther();
            }
        };
        window.addEventListener('paste', paste);
        return () => window.removeEventListener('paste', paste);
    }, [onItem, onOther]);
};
