import { useEffect, useRef, useState } from 'react';
import type { Graph, Route } from './route';

interface Answer { graph: Graph; wanted: number[]; route?: Route }

/** The route for the latest question; the one before stays until the new one is there. */
export const useRoute = (graph: Graph, wanted: number[]) => {
    const worker = useRef<Worker | undefined>(undefined);
    const [answer, setAnswer] = useState<Answer>();
    useEffect(() => () => { worker.current?.terminate(); worker.current = undefined; }, []);
    useEffect(() => {
        // An answer to an older question is of no use, so that search is stopped.
        worker.current?.terminate();
        const search = new Worker(new URL('./routeWorker.ts', import.meta.url), { type: 'module' });
        worker.current = search;
        search.onmessage = (event: MessageEvent<Route>) => { setAnswer({ graph, wanted, route: event.data }); search.terminate(); };
        search.onerror = () => { setAnswer({ graph, wanted }); search.terminate(); };
        search.postMessage({ graph, wanted });
    }, [graph, wanted]);
    const current = answer?.graph === graph && answer.wanted === wanted;
    // Positions only mean something in the tree they were found in.
    const sameTree = answer?.graph.neighbours === graph.neighbours;
    return { route: sameTree ? answer?.route : undefined, searching: !current, failed: current && !answer.route };
};
