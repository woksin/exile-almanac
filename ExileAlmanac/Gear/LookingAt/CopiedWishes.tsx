import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import type { useMarket } from '../../Market/useMarket';
import { Section } from '../../Ui/Page';
import { Match } from '../Wanted/CheckSection';
import { CheckWantedItem } from '../Wanted/Checking/Checking';
import { FoundForm, priceCanConvert } from '../Wanted/FoundForm';
import { Wishes } from '../Wanted/Listing/Listing';
import { useCopyAnswer } from './useCopyAnswer';

const checkWanted = () => new CheckWantedItem();

export const CopiedWishes = ({ text, market }: { text: string; market: ReturnType<typeof useMarket> }) => {
    const [wishes] = Wishes.use({});
    const [choosing, setChoosing] = useState('');
    const [found, setFound] = useState('');
    const result = useCopyAnswer(checkWanted, text, wishes.data);
    const open = (wishes.data ?? []).filter(wish => wish.isOpen);
    const matching = result?.answer?.wishes.filter(match => match.rightClass && !match.unidentified) ?? [];
    if (matching.length === 0 && !result?.message && !found) return null;
    return (
        <Section title='Wishes'>
            {result?.message && <p role='alert' className='bad'>{result.message}</p>}
            {found && <p role='status' className='good'>Found item recorded for {found}.</p>}
            {matching.length > 0 && <div className='offers'>{matching.map(match => {
                const id = String(match.id);
                const wish = open.find(wish => String(wish.id) === id);
                return <ul key={id} className='plain-list'>
                    <Match match={match} />
                    {wish && <li>{choosing === id ? <FoundForm wish={wish} paste={text} fixedCopy money={market.money}
                        canConvert={unit => priceCanConvert(market.prices.data, unit)} onFound={() => setFound(match.name)} onDone={() => setChoosing('')} /> :
                        <Button outlined label='Found a wish' aria-label={`Found a wish: ${match.name}`} onClick={() => setChoosing(id)} />}</li>}
                </ul>;
            })}</div>}
        </Section>
    );
};
