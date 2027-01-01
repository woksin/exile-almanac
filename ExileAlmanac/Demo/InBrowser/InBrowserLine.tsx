import { Fragment } from 'react';
import { useAside } from './asides';
import { samples } from './samples';

/** The same event as Ctrl+V gives, so that a sample goes where a copied item would on this page. */
const paste = (text: string) => {
    const clipboardData = new DataTransfer();
    clipboardData.setData('text/plain', text);
    document.body.dispatchEvent(new ClipboardEvent('paste', { clipboardData, bubbles: true, cancelable: true }));
};

export const InBrowserLine = () => {
    const aside = useAside();
    return (
        <div className='demo-line across'>
            <p>This is invented play, and nothing can be saved here. <a href='https://github.com/woksin/exile-almanac#run-it'>Run the almanac</a> to see your own.</p>
            <p>Items copied in the game can be pasted on any page. Try it with {samples.map(({ name, text }, index) => (
                <Fragment key={name}>{index > 0 && (index === samples.length - 1 ? ' or ' : ', ')}<button type='button' className='as-link' onClick={() => paste(text)}>{name}</button></Fragment>
            ))}.</p>
            <p role='status'>{aside}</p>
        </div>
    );
};
