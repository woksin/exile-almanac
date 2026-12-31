import { Component, type ReactNode } from 'react';
import { Notice } from '../Ui/QueryView';

interface PageBoundaryProps { children: ReactNode }

/** Keeps the navigation in place when one page fails to draw. */
export class PageBoundary extends Component<PageBoundaryProps, { failed: boolean }> {
    state = { failed: false };

    static getDerivedStateFromError = () => ({ failed: true });

    render() {
        return this.state.failed
            ? <main className='page'><Notice failed title='This page could not be drawn'>Your recorded data is safe. Reload the page, or open another one from the menu.</Notice></main>
            : this.props.children;
    }
}
