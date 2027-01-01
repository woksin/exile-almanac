import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { MyCharacters } from '../../Journal/Characters/Listing/Listing';
import type { Money } from '../../Market/units';
import { useMarket } from '../../Market/useMarket';
import { failure } from '../../Ui/failure';
import { formatAmount, plural } from '../../Ui/format';
import { Page, Section } from '../../Ui/Page';
import { PriceInput, type RealUnit } from '../../Ui/PriceInput';
import { Notice, QueryView } from '../../Ui/QueryView';
import { wishedStat } from '../gearLabels';
import { formatDamage } from '../ItemNumbersSummary';
import { damageLabels } from './damageLabels';
import { CheckSection } from './CheckSection';
import { FindWantedItem } from './Finding/Finding';
import { GiveUpSearch } from './GivingUp/GivingUp';
import { Wishes, type WantedItem } from './Listing/Listing';
import { WishFromItem } from './Starting/Starting';
import { WishForm } from './WishForm';

interface WishMoney { money: Money; canConvert: (unit: RealUnit) => boolean }

const FoundForm = ({ wish, paste, money, canConvert, onDone }: WishMoney & { wish: WantedItem; paste: string; onDone: () => void }) => {
    const [text, setText] = useState(paste);
    const [amount, setAmount] = useState('');
    const [unit, setUnit] = useState<RealUnit>('divine');
    const [message, setMessage] = useState('');
    const [find] = FindWantedItem.use();
    const id = String(wish.id);
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        if (amount !== '' && !canConvert(unit)) { setMessage('There is no rate for this currency yet. Enter the price in Divine Orbs.'); return; }
        const result = await Object.assign(find, { wishId: wish.id, text, paidDivine: amount === '' ? undefined : money.toDivine(Number(amount), unit) }).execute();
        setMessage(failure(result));
        if (result.isSuccess) onDone();
    };
    return (
        <form onSubmit={event => void submit(event)}>
            <div className='field'><label htmlFor={`found-${id}`}>Copied item</label><textarea id={`found-${id}`} className='plain' required rows={4} spellCheck={false} value={text} onChange={event => setText(event.target.value)} /></div>
            <div className='bar'><PriceInput id={`paid-${id}`} label='Paid (optional)' amount={amount} unit={unit} optional onAmount={setAmount} onUnit={setUnit} />
                <Button label='Record found item' type='submit' /><Button text type='button' label='Cancel' onClick={onDone} /></div>
            {message && <p className='bad' role='alert'>{message}</p>}
        </form>
    );
};

const WishRow = ({ wish, paste, money, canConvert, onEdit }: WishMoney & { wish: WantedItem; paste: string; onEdit?: () => void }) => {
    const [finding, setFinding] = useState(false);
    const [message, setMessage] = useState('');
    const [giveUp] = GiveUpSearch.use();
    const [confirm] = useConfirmationDialog('Stop looking?', 'The wish will stay in your closed list.', DialogButtons.YesNo);
    const close = async () => {
        if (await confirm() !== DialogResult.Yes) return;
        setMessage(failure(await Object.assign(giveUp, { wishId: wish.id }).execute()));
    };
    const { details } = wish;
    return (
        <li className='offer' id={`wish-${String(wish.id)}`}>
            <div className='offer-line'>
                <div>
                    <h3>{details.name}</h3>
                    <p className='quiet'>{details.itemClass}{details.character && ` for ${details.character}`}. {details.reason}</p>
                </div>
                <div>
                    {details.damage && <p>Must have: {damageLabels[details.damage.kind]} damage per second, at least {formatDamage(details.damage.minimum)}.</p>}
                    {details.modifiers.length > 0 && <ul className='plain-list'>{details.modifiers.map((line, index) => <li key={index} className={line.required ? undefined : 'quiet'}>{line.required ? 'Must have' : 'Nice to have'}: {wishedStat(line.words)}{line.minimum != null && `, at least ${formatAmount(line.minimum)}`}.</li>)}</ul>}
                    <p className='quiet'>{details.budgetDivine == null ? 'No maximum price set' : `${wish.isOpen ? 'Pay' : 'Wanted to pay'} at most ${money.format(details.budgetDivine)}`}
                        {wish.closedAt != null && (wish.paidDivine == null ? ' · No price recorded' : wish.paidDivine === 0 ? ' · Paid nothing' : ` · Paid ${money.format(wish.paidDivine)}`)}</p>
                </div>
                {!wish.isOpen ? <p>{wish.foundItem ? `Found ${wish.foundItem}` : 'No longer wanted'} · {wish.daysSearched === 0 ? 'Less than a day' : plural(wish.daysSearched, 'day')} looking</p> : (
                    <div className='page-actions'><Button outlined size='small' label='Edit' onClick={onEdit} /><Button outlined size='small' label='Found it' aria-expanded={finding} onClick={() => setFinding(!finding)} /><Button text size='small' label='No longer wanted' onClick={() => void close()} /></div>
                )}
            </div>
            {wish.isOpen && finding && <FoundForm wish={wish} paste={paste} money={money} canConvert={canConvert} onDone={() => setFinding(false)} />}
            {message && <p className='bad' role='alert'>{message}</p>}
        </li>
    );
};

const noWishes: WantedItem[] = [];

export const WantedPage = () => {
    const { league, prices, money } = useMarket();
    const [wishes] = Wishes.use({});
    const [characters] = MyCharacters.use();
    const [params, setParams] = useSearchParams();
    const from = params.get('from') ?? '';
    const [starter] = WishFromItem.when(!!from).use({ itemId: from });
    const [text, setText] = useState('');
    const [draft, setDraft] = useState<string>();
    const rows = wishes.data ?? noWishes;
    const open = rows.filter(wish => wish.isOpen);
    const closed = rows.filter(wish => !wish.isOpen);
    const editing = open.find(wish => String(wish.id) === draft);
    const linked = rows.find(wish => String(wish.id) === params.get('wish'));
    const canConvert = (unit: RealUnit) => unit === 'divine' || !!prices.data?.some(line => line.id === (unit === 'chaos' ? 'CurrencyRerollRare' : 'CurrencyAddModToRare') && line.divine > 0);
    const done = () => { setDraft(undefined); if (from) setParams({}, { replace: true }); };
    return (
        <Page title='Wanted' lead='Write down what you are looking for. Check a copied item against your wishes and what you wear.'>
            {linked && <p><a href={`#wish-${String(linked.id)}`}>Go to {linked.details.name}</a></p>}
            <CheckSection league={league} wishes={rows} text={text} onText={setText} />
            <Section title='Wish list'>
                {from && starter.hasExceptions && <Notice title='Could not load the item' failed>Try again from the Notebook or Gear page.</Notice>}
                {from && !starter.hasExceptions && (starter.isPerforming ? <p role='status'>Loading the item…</p> : starter.data?.name ? null : <p className='quiet'>That item is not in the notebook. Start a blank wish instead.</p>)}
                {(draft !== undefined || !!from && !!starter.data?.name) ? (
                    <WishForm key={draft ?? from} wish={editing} starter={draft === undefined ? starter.data : undefined} character={params.get('character') ?? ''}
                        characters={characters.data?.map(character => character.id) ?? []} money={money} canConvert={canConvert} onDone={done} />
                ) : <Button label='New wish' onClick={() => setDraft('')} />}
                <QueryView result={wishes} empty={<p className='quiet'>No wishes yet. Add one, or start with an item from Notebook or Gear.</p>}>
                    {() => open.length === 0 ? <p className='quiet'>Nothing open. Add a wish when you know what you want next.</p> : <ul className='offers'>{open.map(wish => <WishRow key={String(wish.id)} wish={wish} paste={text} money={money} canConvert={canConvert} onEdit={() => setDraft(String(wish.id))} />)}</ul>}
                </QueryView>
            </Section>
            <Section title='Closed wishes'>
                {closed.length === 0 ? <p className='quiet'>When you find an item or stop looking, the wish stays here.</p> : <ul className='offers'>{closed.map(wish => <WishRow key={String(wish.id)} wish={wish} paste='' money={money} canConvert={canConvert} />)}</ul>}
            </Section>
        </Page>
    );
};
