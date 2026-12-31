import { Link, NavLink, Outlet, useLocation } from 'react-router-dom';
import { WhereaboutsBar } from '../Journal/Now/WhereaboutsBar';
import { ReachedNotifier } from '../Market/Watches/ReachedNotifier';
import { navigation } from './navigation';
import { PageBoundary } from './PageBoundary';

const notice = 'This product isn’t affiliated with or endorsed by Grinding Gear Games in any way.';

export const AppShell = () => (
    <div className='shell'>
        <nav className='rail' aria-label='Main'>
            <Link to='/' className='rail-name'>Exile Almanac</Link>
            {navigation.map(group => (
                <section key={group.title} aria-label={group.title}>
                    <h2>{group.title}</h2>
                    {group.items.map(item => (
                        <NavLink key={item.path} to={item.path} end={item.path === '/'} className='rail-link'>{item.label}</NavLink>
                    ))}
                </section>
            ))}
            <footer>{notice}</footer>
        </nav>
        <div className='main'>
            <WhereaboutsBar />
            <PageBoundary key={useLocation().pathname}><Outlet /></PageBoundary>
            <footer className='page-foot'>{notice}</footer>
            <ReachedNotifier />
        </div>
    </div>
);
