import { useEffect, useRef, useState, type KeyboardEvent } from 'react';
import { Link, NavLink, useLocation } from 'react-router-dom';
import { findShortcut } from '../Finding/useFind';
import { arrange, useMenuChoice } from './menuChoice';
import { navigation } from './navigation';

const paths = navigation.flatMap(group => group.items.map(item => item.path));

/** Such a page is only marked when it is the one open, so that the menu marks one page at a time. */
const hasPagesBelow = (path: string) => path === '/' || paths.some(other => other.startsWith(`${path}/`));

/**
 * The main menu. On a wide screen it is a column beside the page; on a narrow one a bar with Find and a button
 * that opens the same groups across the width.
 */
export const Menu = ({ notice, onFind }: { notice: string; onFind: () => void }) => {
    const [open, setOpen] = useState(false);
    const toggle = useRef<HTMLButtonElement>(null);
    const panel = useRef<HTMLDivElement>(null);
    const { key } = useLocation();
    const { places } = useMenuChoice();
    const [openedAt, setOpenedAt] = useState(key);

    // Any navigation closes it, also one that did not start in the menu.
    if (openedAt !== key) {
        setOpenedAt(key);
        setOpen(false);
    }
    useEffect(() => { if (open) panel.current?.querySelector('a')?.focus(); }, [open]);

    const onKeyDown = (event: KeyboardEvent) => {
        if (event.key !== 'Escape' || !open) return;
        setOpen(false);
        toggle.current?.focus();
    };

    return (
        <nav className='rail' aria-label='Main' onKeyDown={onKeyDown}>
            <div className='rail-bar'>
                <Link to='/' className='rail-name'>Exile Almanac</Link>
                <button type='button' className='rail-button rail-find' onClick={onFind} aria-haspopup='dialog'>
                    Find <kbd aria-hidden='true'>{findShortcut}</kbd>
                </button>
                <button ref={toggle} type='button' className='rail-button rail-toggle' aria-expanded={open} aria-controls='rail-menu' onClick={() => setOpen(!open)}>Menu</button>
            </div>
            <div ref={panel} id='rail-menu' className={open ? 'rail-menu open' : 'rail-menu'}>
                {arrange(places).map(group => (
                    <section key={group.title} aria-label={group.title}>
                        <h2>{group.title}</h2>
                        {group.items.map(item => (
                            <NavLink key={item.path} to={item.path} end={hasPagesBelow(item.path)} className='rail-link' onClick={() => setOpen(false)}>{item.label}</NavLink>
                        ))}
                    </section>
                ))}
                <footer>{notice}</footer>
            </div>
        </nav>
    );
};
