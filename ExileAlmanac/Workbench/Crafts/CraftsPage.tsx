import { useMemo, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import type { PriceLine } from '../../Market/Prices/Listing/Listing';
import { UnitPicker } from '../../Market/UnitPicker';
import { useMarket } from '../../Market/useMarket';
import type { Money } from '../../Market/units';
import { failure } from '../../Ui/failure';
import { formatDateTime, formatPercent } from '../../Ui/format';
import { Figure, Figures, Page, Section } from '../../Ui/Page';
import { PriceInput, type RealUnit } from '../../Ui/PriceInput';
import { Notice, QueryView } from '../../Ui/QueryView';
import { FinishCraft } from './Finishing/Finishing';
import { CraftState } from './Listing/CraftState';
import { CraftsInLeague, type Craft } from './Listing/Listing';
import { SpendOnCraft } from './Spending/Spending';
import { StartCraft } from './Starting/Starting';

const StartForm = ({ league, money }: { league: string; money: Money }) => {
    const [goal, setGoal] = useState('');
    const [text, setText] = useState('');
    const [amount, setAmount] = useState('');
    const [unit, setUnit] = useState<RealUnit>('exalted');
    const [message, setMessage] = useState('');
    const [command] = StartCraft.use();
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(command, { craftId: Guid.create(), league, goal, itemText: text, baseDivine: money.toDivine(Number(amount || 0), unit) }).execute();
        setMessage(failure(result));
        if (result.isSuccess) { setGoal(''); setText(''); setAmount(''); }
    };
    return (
        <form onSubmit={event => void submit(event)}>
            <div className='bar'>
                <div className='field' style={{ flex: '1 1 18rem' }}><label htmlFor='craft-goal'>What you want to make</label><input id='craft-goal' className='plain' required maxLength={120} value={goal} onChange={event => setGoal(event.target.value)} /></div>
                <PriceInput id='craft-base' label='The base cost' amount={amount} unit={unit} optional onAmount={setAmount} onUnit={setUnit} />
            </div>
            <div className='field' style={{ marginBottom: '0.9rem' }}><label htmlFor='craft-text'>The base item, copied with Ctrl+C (optional)</label><textarea id='craft-text' className='plain' rows={2} value={text} onChange={event => setText(event.target.value)} /></div>
            <Button type='submit' label='Start this craft' />
            {message && <p role='alert' className='bad'>{message}</p>}
        </form>
    );
};

const Underway = ({ craft, prices, money }: { craft: Craft; prices: PriceLine[]; money: Money }) => {
    const [name, setName] = useState('');
    const [count, setCount] = useState('1');
    const [note, setNote] = useState('');
    const [finishing, setFinishing] = useState(false);
    const [amount, setAmount] = useState('');
    const [unit, setUnit] = useState<RealUnit>('divine');
    const [lesson, setLesson] = useState('');
    const [message, setMessage] = useState('');
    const [spend] = SpendOnCraft.use();
    const [finish] = FinishCraft.use();
    const id = String(craft.id);
    const totals = useMemo(() => {
        const sums = new Map<string, { itemId: string; name: string; count: number; divine: number }>();
        craft.steps.forEach(step => {
            const sum = sums.get(step.itemId) ?? { itemId: step.itemId, name: step.name, count: 0, divine: 0 };
            sums.set(step.itemId, { ...sum, count: sum.count + step.count, divine: sum.divine + step.count * step.divineEach });
        });
        return [...sums.values()].sort((one, other) => other.divine - one.divine);
    }, [craft.steps]);
    const use = async (itemId: string, amountUsed: number, what: string) => {
        const result = await Object.assign(spend, { craftId: craft.id, itemId, count: amountUsed, note: what }).execute();
        setMessage(failure(result));
        return result.isSuccess;
    };
    const add = async (event: React.FormEvent) => {
        event.preventDefault();
        const line = prices.find(price => price.name.toLowerCase() === name.trim().toLowerCase());
        if (!line) { setMessage(`There is no item called “${name}” among the prices. Choose one from the list.`); return; }
        if (await use(line.id, Number(count), note)) { setName(''); setCount('1'); setNote(''); }
    };
    const close = async (event: React.FormEvent) => {
        event.preventDefault();
        setMessage(failure(await Object.assign(finish, { craftId: craft.id, resultDivine: money.toDivine(Number(amount), unit), lesson }).execute()));
    };
    return (
        <Section title={craft.goal} note={`${craft.base ? `${craft.base.name}. ` : ''}Started ${formatDateTime(craft.startedAt)}`}>
            <Figures><Figure label='Spent so far' value={money.format(craft.spentDivine)} />{craft.baseDivine > 0 && <Figure label='Of that, the base' value={money.format(craft.baseDivine)} />}</Figures>
            {totals.length > 0 && (
                <ul className='plain-list bar' style={{ margin: '0.9rem 0' }} aria-label='Used so far; press one to use one more'>
                    {totals.map(total => <li key={total.itemId}><Button outlined size='small' label={`${total.count} × ${total.name}, ${money.format(total.divine)}`} aria-label={`Use one more ${total.name}`} title='Use one more' onClick={() => void use(total.itemId, 1, '')} /></li>)}
                </ul>
            )}
            <form className='bar' style={{ marginTop: '1rem' }} onSubmit={event => void add(event)}>
                <div className='field'><label htmlFor={`use-${id}`}>Used</label><input id={`use-${id}`} className='plain' list='craft-items' required autoComplete='off' value={name} onChange={event => setName(event.target.value)} style={{ width: '16rem' }} /></div>
                <div className='field'><label htmlFor={`count-${id}`}>How many</label><input id={`count-${id}`} className='plain' type='number' min='1' max='100000' step='1' required value={count} onChange={event => setCount(event.target.value)} style={{ width: '7rem' }} /></div>
                <div className='field' style={{ flex: '1 1 12rem' }}><label htmlFor={`step-${id}`}>What happened (optional)</label><input id={`step-${id}`} className='plain' maxLength={300} value={note} onChange={event => setNote(event.target.value)} /></div>
                <Button type='submit' label='Add' />
                <Button outlined label='Finish' aria-expanded={finishing} onClick={() => setFinishing(!finishing)} />
            </form>
            {finishing && (
                <form className='bar' onSubmit={event => void close(event)}>
                    <PriceInput id={`result-${id}`} label='Worth now (0 if it failed)' amount={amount} unit={unit} onAmount={setAmount} onUnit={setUnit} />
                    <div className='field' style={{ flex: '1 1 14rem' }}><label htmlFor={`lesson-${id}`}>What to remember next time (optional)</label><input id={`lesson-${id}`} className='plain' maxLength={500} value={lesson} onChange={event => setLesson(event.target.value)} /></div>
                    <Button type='submit' label='Save result' />
                </form>
            )}
            {message && <p role='alert' className='bad'>{message}</p>}
            {craft.steps.some(step => step.note) && <details><summary>Notes along the way</summary><ul className='plain-list'>{craft.steps.filter(step => step.note).map((step, index) => <li key={index}>{step.name}: {step.note}</li>)}</ul></details>}
        </Section>
    );
};

export const CraftsPage = () => {
    const { league, prices, money } = useMarket();
    const [crafts] = CraftsInLeague.use({ league });
    return (
        <Page title='Crafts' lead='What each attempt really cost, at the price each orb had when you used it.' actions={<UnitPicker />}>
            <datalist id='craft-items'>{(prices.data ?? []).map(line => <option key={line.id} value={line.name} />)}</datalist>
            <QueryView result={crafts} empty={<Notice title='No crafts yet'>Start one below, and add each orb, essence or omen as you use it.</Notice>}>
                {all => {
                    const finished = all.filter(craft => craft.state === CraftState.finished);
                    const profit = finished.reduce((sum, craft) => sum + craft.resultDivine - craft.spentDivine, 0);
                    return (
                        <>
                            {all.filter(craft => craft.state === CraftState.underway).map(craft => <Underway key={String(craft.id)} craft={craft} prices={prices.data ?? []} money={money} />)}
                            {finished.length > 0 && (
                                <Section title='Finished' note={`${profit >= 0 ? 'Ahead' : 'Behind'} by ${money.format(Math.abs(profit))} over ${finished.length === 1 ? 'one craft' : `${finished.length} crafts`}.`}>
                                    <div className='table-scroll'><table className='ledger'>
                                        <thead><tr><th>Craft</th><th>Finished</th><th className='r'>Cost</th><th className='r'>Worth</th><th className='r'>Return</th></tr></thead>
                                        <tbody>{finished.map(craft => (
                                            <tr key={String(craft.id)}><td><strong>{craft.goal}</strong>{craft.lesson && <p className='quiet'>{craft.lesson}</p>}</td><td>{craft.finishedAt && formatDateTime(craft.finishedAt)}</td><td className='r'>{money.format(craft.spentDivine)}</td><td className='r'>{craft.resultDivine > 0 ? money.format(craft.resultDivine) : 'failed'}</td><td className={`r ${craft.resultDivine >= craft.spentDivine ? 'good' : 'bad'}`}>{craft.spentDivine > 0 ? formatPercent(craft.resultDivine / craft.spentDivine - 1) : ''}</td></tr>
                                        ))}</tbody>
                                    </table></div>
                                </Section>
                            )}
                        </>
                    );
                }}
            </QueryView>
            <Section title='Start a craft'><StartForm league={league} money={money} /></Section>
        </Page>
    );
};
