import { DemoStep } from './DemoStep';
import { CurrentShownPlay } from './Showing';

const underway: Partial<Record<DemoStep, string>> = {
    [DemoStep.writingPlay]: 'It is being written now and shows up by itself, in about a minute.',
    [DemoStep.waitingForPrices]: 'The vault, sales and a craft follow when the prices are in.'
};

export const DemoLine = () => {
    const [result] = CurrentShownPlay.use();
    if (!result.data?.invented) return null;
    return (
        <p className='demo-line' role='status'>
            This is invented play. {underway[result.data.step]
                ?? <>Nothing here is yours. To use your own game log, start the almanac without <code>Almanac__Demo</code>.</>}
        </p>
    );
};
