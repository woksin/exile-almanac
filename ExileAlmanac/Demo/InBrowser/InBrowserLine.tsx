import { useAside } from './asides';

export const InBrowserLine = () => {
    const aside = useAside();
    return (
        <div className='demo-line'>
            <p>This is invented play, and nothing can be saved here. <a href='https://github.com/woksin/exile-almanac#run-it'>Run the almanac</a> to see your own.</p>
            <p role='status'>{aside}</p>
        </div>
    );
};
