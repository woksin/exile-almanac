import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { Page, Section } from '../Ui/Page';
import { allPages, useMenuChoice, type Place } from './menuChoice';
import { navigation } from './navigation';
import { pageAbout } from './pageAbout';

export const AllPagesPage = () => {
    const { places, put, reset } = useMenuChoice();
    const hidden = Object.values(places).filter(place => place === 'hidden').length;
    return (
        <Page title='All pages' lead='What each page answers. Put the ones you use at the top of the menu and hide the ones you do not. Hidden pages keep working: open them here or with Find.'
            actions={Object.keys(places).length > 0 && <Button outlined label='Back to the usual menu' onClick={reset} />}>
            <p className='quiet' role='status'>{hidden > 0 ? `${hidden} hidden in this browser.` : ''}</p>
            {navigation.map(group => (
                <Section key={group.title} title={group.title}>
                    <ul className='page-list'>{group.items.map(item => (
                        <li key={item.path}>
                            <Link to={item.path}>{item.label}</Link>
                            <span className='quiet'>{pageAbout[item.path]}</span>
                            {item.path !== allPages && (
                                <select className='plain' aria-label={`Where ${item.label} is in the menu`} value={places[item.path] ?? 'listed'} onChange={event => put(item.path, event.target.value as Place)}>
                                    <option value='listed'>In the menu</option>
                                    <option value='top'>At the top</option>
                                    <option value='hidden'>Hidden</option>
                                </select>
                            )}
                        </li>
                    ))}</ul>
                </Section>
            ))}
        </Page>
    );
};
