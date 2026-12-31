import type { ReactNode } from 'react';

interface QueryState<T> {
    data: T[];
    isPerforming: boolean;
    isAuthorized: boolean;
    hasExceptions: boolean;
}

interface QueryViewProps<T> {
    result: QueryState<T>;
    empty: ReactNode;
    children: (rows: T[]) => ReactNode;
}

/** Shows a list query's rows, or why there are none. */
export const QueryView = <T,>({ result, empty, children }: QueryViewProps<T>) => {
    if (result.hasExceptions) {
        return <Notice title='This could not be loaded' failed>Check that the almanac and Chronicle are both running, then reload the page.</Notice>;
    }
    if (result.data?.length > 0) return <>{children(result.data)}</>;
    if (result.isPerforming) return <p className='quiet' role='status'>Loading…</p>;
    return <>{empty}</>;
};

export const Notice = ({ title, children, actions, failed }: { title: string; children: ReactNode; actions?: ReactNode; failed?: boolean }) => (
    <div className={failed ? 'notice failed' : 'notice'} role={failed ? 'alert' : undefined}>
        <h3>{title}</h3>
        <p>{children}</p>
        {actions && <div className='notice-actions'>{actions}</div>}
    </div>
);
