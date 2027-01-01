import { lazy, Suspense, useCallback, useEffect, useEffectEvent, useMemo, useRef, useState, type ReactNode } from 'react';
import { ItemPasteContext, looksLikeCopy } from './itemPaste';

const ItemDialog = lazy(async () => ({ default: (await import('../../Gear/LookingAt/ItemDialog')).ItemDialog }));

const inField = (target: EventTarget | null) => target instanceof Element &&
    (target instanceof HTMLElement && target.isContentEditable || !!target.closest('input, textarea, select, [role="textbox"], [role="combobox"]'));

export const ItemPasteProvider = ({ children }: { children: ReactNode }) => {
    const [copy, setCopy] = useState<{ text: string; sequence: number }>();
    const replace = useCallback((text: string) => setCopy(previous => ({ text, sequence: (previous?.sequence ?? 0) + 1 })), []);
    const came = useRef<Element | null>(null);
    const handlers = useRef(new Set<(text: string) => void>());

    const claim = useCallback((handler: (text: string) => void) => {
        handlers.current.add(handler);
        return () => { handlers.current.delete(handler); };
    }, []);
    const open = useCallback((text: string, from = document.activeElement) => {
        came.current = from;
        replace(text);
    }, [replace]);
    const close = () => {
        const previous = came.current;
        setCopy(undefined);
        requestAnimationFrame(() => { if (previous instanceof HTMLElement && previous.isConnected) previous.focus(); });
    };
    const paste = useEffectEvent((event: ClipboardEvent) => {
        if (event.defaultPrevented || inField(event.target)) return;
        const text = event.clipboardData?.getData('text') ?? '';
        if (copy !== undefined) {
            if (looksLikeCopy(text)) { event.preventDefault(); replace(text); }
            return;
        }
        if (document.querySelector('[role="dialog"], [role="alertdialog"]')) return;
        const handler = Array.from(handlers.current).at(-1);
        if (handler) { event.preventDefault(); handler(text); }
        else if (looksLikeCopy(text)) { event.preventDefault(); open(text); }
    });
    useEffect(() => {
        const listener = (event: ClipboardEvent) => paste(event);
        window.addEventListener('paste', listener);
        return () => window.removeEventListener('paste', listener);
    }, []);

    const context = useMemo(() => ({ open, claim }), [open, claim]);
    return (
        <ItemPasteContext.Provider value={context}>
            {children}
            {copy !== undefined && <Suspense fallback={null}><ItemDialog copy={copy.text} sequence={copy.sequence} onClose={close} /></Suspense>}
        </ItemPasteContext.Provider>
    );
};
