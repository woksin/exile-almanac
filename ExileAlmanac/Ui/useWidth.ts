import { useLayoutEffect, useRef, useState } from 'react';

/** The width an element has on the screen, so a chart can be drawn at its real size and keep its text readable. */
export const useWidth = <T extends Element>(first: number) => {
    const element = useRef<T>(null);
    const [width, setWidth] = useState(first);
    useLayoutEffect(() => {
        if (!element.current) return;
        const observer = new ResizeObserver(([entry]) => { if (entry.contentRect.width > 0) setWidth(Math.round(entry.contentRect.width)); });
        observer.observe(element.current);
        return () => observer.disconnect();
    }, []);
    return [element, width] as const;
};
