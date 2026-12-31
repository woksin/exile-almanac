// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import 'reflect-metadata';
import { CratisComponentsProvider } from '@cratis/components';
import ReactDOM from 'react-dom/client';
import './index.css';
import React from 'react';
import { ObservableQueryTransferMode } from '@cratis/arc';
import { Arc } from '@cratis/arc.react';
import App from '../App.tsx';

ReactDOM.createRoot(document.getElementById('root')!).render(
    <React.StrictMode>
        {/* Delta updates add new items last, which would put the newest session or map at the bottom of a list sorted by the server. */}
        <Arc observableQueryTransferMode={ObservableQueryTransferMode.Full}>
            <CratisComponentsProvider toaster>
                <App />
            </CratisComponentsProvider>
        </Arc>
    </React.StrictMode>
);
