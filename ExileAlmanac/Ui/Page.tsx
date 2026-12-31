import { useEffect, type ReactNode } from 'react';

interface PageProps {
    title: string;
    lead?: ReactNode;
    actions?: ReactNode;
    children: ReactNode;
}

export const Page = ({ title, lead, actions, children }: PageProps) => {
    useEffect(() => { document.title = `${title} · Exile Almanac`; }, [title]);
    return (
        <main className='page'>
            <header className='page-head'>
                <div>
                    <h1>{title}</h1>
                    {lead && <p>{lead}</p>}
                </div>
                {actions && <div className='page-actions'>{actions}</div>}
            </header>
            {children}
        </main>
    );
};

export const Section = ({ title, note, children }: { title: string; note?: ReactNode; children: ReactNode }) => (
    <section className='section'>
        <header>
            <h2>{title}</h2>
            {note && <p>{note}</p>}
        </header>
        {children}
    </section>
);

export const Figures = ({ children }: { children: ReactNode }) => <dl className='figures'>{children}</dl>;

export const Figure = ({ label, value, unit, tone }: { label: string; value: ReactNode; unit?: string; tone?: 'good' | 'bad' }) => (
    <div className='figure'>
        <dt>{label}</dt>
        <dd className={tone}>{value}{unit && <small>{unit}</small>}</dd>
    </div>
);
