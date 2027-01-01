import { useCallback, useEffect, useRef, useState } from 'react';

export const findShortcut = /Mac|iPhone|iPad/.test(navigator.platform) ? '⌘K' : 'Ctrl K';

const writingIn = (target: EventTarget | null) =>
    target instanceof HTMLElement && (target.isContentEditable || target.matches('input, textarea, select, [role="combobox"]'));

const isFindKey = (event: KeyboardEvent) => {
    if ((event.ctrlKey || event.metaKey) && !event.altKey && !event.shiftKey) return event.key.toLowerCase() === 'k';
    return event.key === '/' && !event.ctrlKey && !event.metaKey && !event.altKey && !writingIn(event.target);
};

/** Whether Find is open, its shortcuts, and giving focus back to where it was when it closes. */
export const useFind = () => {
    const [finding, setFinding] = useState(false);
    const came = useRef<Element | null>(null);

    const openFind = useCallback(() => {
        // Another dialog keeps the keyboard until it is closed.
        if (document.querySelector('[role="dialog"], [role="alertdialog"]')) return;
        came.current = document.activeElement;
        setFinding(true);
    }, []);

    const closeFind = useCallback(() => {
        setFinding(false);
        setTimeout(() => {
            if (came.current instanceof HTMLElement && came.current.isConnected) came.current.focus();
        });
    }, []);

    useEffect(() => {
        const onKeyDown = (event: KeyboardEvent) => {
            if (event.defaultPrevented || !isFindKey(event)) return;
            event.preventDefault();
            openFind();
        };
        window.addEventListener('keydown', onKeyDown);
        return () => window.removeEventListener('keydown', onKeyDown);
    }, [openFind]);

    const leaveFind = () => { setFinding(false); return came.current; };

    return { finding, openFind, closeFind, leaveFind };
};
