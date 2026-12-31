import { useLayoutEffect, useState } from 'react';

/** The width an element has on the screen, so a chart can be drawn at its real size and keep its text readable. The element may appear later than the component. */
export const useWidth = <T extends Element>(first: number) => {
    const [element, setElement] = useState<T | null>(null);
    const [width, setWidth] = useState(first);
    useLayoutEffect(() => {
        if (!element) return;
        if (element.clientWidth > 0) setWidth(element.clientWidth);
        const observer = new ResizeObserver(([entry]) => { if (entry.contentRect.width > 0) setWidth(Math.round(entry.contentRect.width)); });
        observer.observe(element);
        return () => observer.disconnect();
    }, [element]);
    return [setElement, width] as const;
};
