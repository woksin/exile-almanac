import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { useMarket } from '../../Market/useMarket';
import { plural } from '../../Ui/format';
import { Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { roundThreshold, sortIntoTiers, startTiers, writeFilter, type Tier } from './writeFilter';

const stored = 'almanac.filter-tiers';
const load = (): Record<string, number> => {
    try { return JSON.parse(localStorage.getItem(stored) ?? '{}') as Record<string, number>; }
    catch { return {}; }
};
const css = (color: string) => { const [red, green, blue, alpha = '255'] = color.split(' '); return `rgb(${red} ${green} ${blue} / ${Number(alpha) / 255})`; };

export const FilterPage = () => {
    const { league, prices, money } = useMarket();
    const [chosen, setChosen] = useState(load);
    const [message, setMessage] = useState('');
    const tiers = startTiers.map((tier): Tier => ({
        ...tier,
        from: typeof chosen[tier.id] === 'number' ? chosen[tier.id] : money.toDivine(roundThreshold(money.inUnit(tier.from, 'exalted')), 'exalted')
    }));
    const groups = sortIntoTiers(prices.data ?? [], tiers);
    const move = (id: string, exalted: number) => {
        const next = { ...chosen, [id]: money.toDivine(exalted, 'exalted') };
        setChosen(next);
        localStorage.setItem(stored, JSON.stringify(next));
    };
    const text = () => writeFilter(prices.data ?? [], tiers, league, new Date());
    const copy = async () => {
        try { await navigator.clipboard.writeText(text()); setMessage('Copied. Paste it at the very top of your filter file, then reload the filter in the game’s options.'); }
        catch { setMessage('The browser did not allow copying. Download the file instead.'); }
    };
    const download = () => {
        const url = URL.createObjectURL(new Blob([text()], { type: 'text/plain' }));
        Object.assign(document.createElement('a'), { href: url, download: 'exile-almanac.filter' }).click();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
        setMessage('Downloaded. Put it next to your own filter, and add the line below at the top of that filter.');
    };
    return (
        <Page title='Loot filter' lead='Labels for currency and other stackable drops, sized by what they sell for today. Goes on top of the filter you already use.'>
            <QueryView result={prices} empty={<Notice title='Prices come first' actions={<Link to='/prices'>Go to prices</Link>}>The filter sorts drops by the prices the almanac follows, and it has none yet.</Notice>}>
                {() => (
                    <>
                        {groups.map(({ tier, lines }, index) => (
                            <Section key={tier.id} title={tier.name} note={plural(lines.length, 'item')}>
                                {index < groups.length - 1
                                    ? <div className='bar'><div className='field'><label htmlFor={`tier-${tier.id}`}>From this many Exalted Orbs</label><input id={`tier-${tier.id}`} className='plain' type='number' min='0' step='any' value={Number(money.inUnit(tier.from, 'exalted').toPrecision(3))} onChange={event => move(tier.id, Number(event.target.value))} style={{ width: '9rem' }} /></div></div>
                                    : <p className='quiet' style={{ marginBottom: '0.8rem' }}>Everything cheaper than the tier above.</p>}
                                <ul className='drops'>{lines.slice(0, 14).map(line => <li key={line.id} title={money.format(line.divine)} style={{ color: css(tier.text), background: css(tier.background), borderColor: css(tier.border), fontSize: `${tier.size / 40}rem` }}>{line.name}</li>)}{lines.length > 14 && <li className='more'>and {lines.length - 14} more</li>}</ul>
                            </Section>
                        ))}
                        <Section title='Take it into the game'>
                            <div className='page-actions'><Button label='Copy the rules' onClick={() => void copy()} /><Button outlined label='Download as a file' onClick={download} /></div>
                            <p role='status' style={{ marginTop: '0.8rem' }}>{message}</p>
                            <p className='quiet' style={{ marginTop: '0.4rem' }}>With the file, your own filter needs this as its first line: <code>Import "exile-almanac.filter" Optional</code></p>
                        </Section>
                    </>
                )}
            </QueryView>
        </Page>
    );
};
