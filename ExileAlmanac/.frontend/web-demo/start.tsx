import 'reflect-metadata';
import React from 'react';
import ReactDOM from 'react-dom/client';
import { Globals } from '@cratis/arc';
import { Arc } from '@cratis/arc.react';
import { QueryTransportMethod } from '@cratis/arc/queries';
import { CratisComponentsProvider } from '@cratis/components';
import App from '../../App';
import { InBrowserLine } from '../../Demo/InBrowser/InBrowserLine';
import '../index.css';

// The answers never change, so asking once is enough.
const day = 86400000;
Globals.queryPollingOptions = { ...Globals.queryPollingOptions, intervalMs: day, maxIntervalMs: day };

ReactDOM.createRoot(document.getElementById('root')!).render(
    <React.StrictMode>
        {/* Polling is plain GET requests, which the stand-in for the server can answer. */}
        <Arc queryTransportMethod={QueryTransportMethod.Polling}>
            <CratisComponentsProvider toaster>
                <InBrowserLine />
                <App />
            </CratisComponentsProvider>
        </Arc>
    </React.StrictMode>
);
