import { useCallback } from 'react';
import { usePagePaste } from '../Finding/ItemPaste/itemPaste';
import { isCopiedItem } from './gearLabels';

/** Gives the items pasted on the page, outside fields. */
export const usePastedText = (onItem: (text: string) => void, onOther: () => void) => {
    usePagePaste(useCallback((text: string) => isCopiedItem(text) ? onItem(text) : onOther(), [onItem, onOther]));
};
