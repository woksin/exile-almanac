import { CurrentShownPlay } from './Showing';

export const DemoLine = () => {
    const [result] = CurrentShownPlay.use();
    if (!result.data?.invented) return null;
    return (
        <p className='demo-line'>
            This is invented play. Nothing here is yours. To use your own game log, start the almanac without <code>Almanac__Demo</code>.
        </p>
    );
};
