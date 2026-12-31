import { findRoute, type Graph } from './route';

// Eight wanted passives can take longer than a frame, so the search stays off the page's own thread.
self.onmessage = (event: MessageEvent<{ graph: Graph; wanted: number[] }>) => self.postMessage(findRoute(event.data.graph, event.data.wanted));
