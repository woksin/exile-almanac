import { useState } from 'react';
import { Link } from 'react-router-dom';
import type { Money } from '../../Market/units';
import { formatWhole, plural } from '../../Ui/format';
import { Figure, Figures, Section } from '../../Ui/Page';
import { Notice } from '../../Ui/QueryView';
import { DropScope } from './Rates/DropScope';
import type { DropRates, ItemRate } from './Rates/Rates';
import { inWords } from './rateWords';

const roundUpTo = 5;

const chancesOf = (item: ItemRate) => `/chances?${new URLSearchParams({ percent: String(Number(item.per100.toPrecision(3))), item: item.name })}`;

const Range = ({ item, end }: { item: ItemRate; end: number }) => (
    <div className='rate-track' aria-hidden='true'>
        <span className='rate-range' style={{ left: `${100 * item.low / end}%`, width: `${100 * (item.high - item.low) / end}%` }} />
        <span className='rate-seen' style={{ left: `${100 * item.per100 / end}%` }} />
    </div>
);

const Rates = ({ rates }: { rates: DropRates }) => {
    const end = Math.min(100, Math.ceil(Math.max(...rates.items.map(item => item.high)) / roundUpTo) * roundUpTo);
    return (
        <>
            <ul className='plain-list'>{rates.items.map(item => (
                <li key={item.name} className='rate'>
                    <div><h3>{item.name}</h3><p className='quiet'>in {item.mapsWith} of {plural(rates.maps, 'map')}{item.found > item.mapsWith && `, ${formatWhole(item.found)} in all`}</p></div>
                    <div><p>{inWords(item.low, item.high)}. <Link to={chancesOf(item)} aria-label={`Chances of ${item.name} over many maps`}>Over many maps</Link></p><Range item={item} end={end} /></div>
                </li>
            ))}</ul>
            <p className='quiet'>The mark is what you saw, and the band is where the true rate most likely lies. All bands run from 0 to {end} of 100 maps. A range made this way holds the true rate about 19 times out of 20, as long as the maps were alike. More maps make it narrower.</p>
        </>
    );
};

const TooFew = ({ rates }: { rates: DropRates }) => (
    <Notice title={`${formatWhole(rates.maps)} of ${rates.mapsNeeded} maps so far`}>
        With so few maps one lucky drop would change everything, so no rate is shown yet.
        {rates.items.length > 0 && ` Found so far: ${rates.items.map(item => `${item.name} in ${plural(item.mapsWith, 'map')}`).join(', ')}.`}
    </Notice>
);

export const RateSection = ({ all, money }: { all: DropRates[]; money: Money }) => {
    const [id, setId] = useState('');
    const rates = all.find(one => one.id === id) ?? all[0];
    const options = (scope: DropScope) => all.filter(one => one.scope === scope).map(one => <option key={one.id} value={one.id}>{one.name} ({formatWhole(one.maps)})</option>);
    const strategies = options(DropScope.strategy);
    return (
        <Section title='How often things drop' note='Only from whole maps you logged.'>
            <div className='bar'>
                <div className='field'>
                    <label htmlFor='rate-scope'>Maps to look at</label>
                    <select id='rate-scope' className='plain' value={rates.id} onChange={event => setId(event.target.value)}>
                        {options(DropScope.everything).length > 0 && <option value={all[0].id}>All logged maps ({formatWhole(all[0].maps)})</option>}
                        {strategies.length > 0 && <optgroup label='By strategy'>{strategies}</optgroup>}
                        <optgroup label='By area'>{options(DropScope.area)}</optgroup>
                    </select>
                </div>
            </div>
            <Figures>
                <Figure label='Maps that count' value={formatWhole(rates.maps)} />
                <Figure label='Worth that day, as far as known' value={money.format(rates.thenDivine)} />
                <Figure label='Worth today' value={money.format(rates.nowDivine)} />
                {rates.enough && <Figure label='Today, per map' value={money.format(rates.nowDivine / rates.maps)} />}
                {rates.unpriced > 0 && <Figure label='Without a price' value={formatWhole(rates.unpriced)} unit={rates.unpriced === 1 ? 'drop' : 'drops'} />}
            </Figures>
            <div className='rate-body'>
                {!rates.enough ? <TooFew rates={rates} />
                    : rates.items.length > 0 ? <Rates rates={rates} />
                        : <Notice title='Nothing found in these maps'>You logged {plural(rates.maps, 'map')} here without noting a drop. That counts too.</Notice>}
            </div>
        </Section>
    );
};
