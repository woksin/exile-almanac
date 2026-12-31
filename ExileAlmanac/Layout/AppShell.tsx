import { useEffect } from 'react';
import { Outlet, useLocation } from 'react-router-dom';
import { DemoLine } from '../Demo/Showing/DemoLine';
import { FindDialog } from '../Finding/FindDialog';
import { rememberPage } from '../Finding/pages';
import { useFind } from '../Finding/useFind';
import { WhereaboutsBar } from '../Journal/Now/WhereaboutsBar';
import { ReachedNotifier } from '../Market/Watches/ReachedNotifier';
import { Menu } from './Menu';
import { PageBoundary } from './PageBoundary';

const notice = 'This product isn’t affiliated with or endorsed by Grinding Gear Games in any way.';

export const AppShell = () => {
    const { pathname } = useLocation();
    const { finding, openFind, closeFind } = useFind();
    useEffect(() => { rememberPage(pathname); }, [pathname]);
    return (
        <div className='shell'>
            <Menu notice={notice} onFind={openFind} />
            <div className='main'>
                <DemoLine />
                <WhereaboutsBar />
                <PageBoundary key={pathname}><Outlet /></PageBoundary>
                <footer className='page-foot'>{notice}</footer>
                <ReachedNotifier />
            </div>
            {finding && <FindDialog onClose={closeFind} />}
        </div>
    );
};
