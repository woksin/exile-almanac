import { Link } from 'react-router-dom';
import { Page } from '../Ui/Page';

export const NotFoundPage = () => (
    <Page title='No such page' lead='The address does not match anything in the almanac.'>
        <Link to='/'>Go to Today</Link>
    </Page>
);
