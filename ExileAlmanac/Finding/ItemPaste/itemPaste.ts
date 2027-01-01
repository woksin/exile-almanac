import { createContext, useContext, useEffect } from 'react';
import { readCopiedItems } from '../../Vault/Items/readItem';

export const maximumCopyLength = 8000;
export const looksLikeCopy = (text: string) => text.length <= maximumCopyLength && /^Item Class:[^\S\r\n]*[^\s]/m.test(text) && readCopiedItems(text).length === 1;

interface ItemPaste {
    open: (text: string, from?: Element | null) => void;
    claim: (handler: (text: string) => void) => () => void;
}

export const ItemPasteContext = createContext<ItemPaste | undefined>(undefined);
export const useItemPaste = () => {
    const context = useContext(ItemPasteContext);
    if (!context) throw new Error('ItemPasteProvider is missing.');
    return context;
};

/** Reserve pastes outside fields for the mounted page, even if it does not use the pasted text. */
export const usePagePaste = (handler: (text: string) => void) => {
    const { claim } = useItemPaste();
    useEffect(() => claim(handler), [claim, handler]);
};
