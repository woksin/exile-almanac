import { Link } from 'react-router-dom';
import { Notice } from '../../Ui/QueryView';

export const NothingRecorded = () => (
    <Notice title='Nothing recorded yet' actions={<Link to='/log'>Set up the game log</Link>}>
        The almanac fills itself from the log Path of Exile 2 already writes. Show it where that file is, and your past sessions appear here.
    </Notice>
);
