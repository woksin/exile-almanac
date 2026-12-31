import { useCallback, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import type { PriceLine } from '../../Market/Prices/Listing/Listing';
import { UnitPicker } from '../../Market/UnitPicker';
import { useMarket } from '../../Market/useMarket';
import { formatDateTime, formatWhole } from '../../Ui/format';
import { Figure, Figures, Page, Section } from '../../Ui/Page';
import { Notice } from '../../Ui/QueryView';
import { TimeChart } from '../../Ui/TimeChart';
import { AddItems } from './AddItems';
import { CountVault, ItemCount } from './Counting/Counting';
import { WorthInLeague } from './Listing/Listing';
import { WorthBridge } from './WorthBridge';

const tone = (value: number) => value < 0 ? 'bad' as const : value > 0 ? 'good' as const : undefined;

export const WorthPage = () => {
    const { league, prices, money } = useMarket();
    const [worth] = WorthInLeague.use({ league });
    const [command] = CountVault.use();
    const [draft, setDraft] = useState<Record<string, number>>();
    const [message, setMessage] = useState('');
    const vault = worth.data?.[0];
    const lines = useMemo(() => new Map((prices.data ?? []).map(line => [line.id, line])), [prices.data]);
    const counted = useMemo(() => Object.fromEntries((vault?.items ?? []).map(item => [item.itemId, item.count])), [vault]);
    const counts = draft ?? counted;
    const signed = (value: number) => `${value > 0 ? '+' : ''}${money.format(value)}`;

    const change = useCallback((id: string, next: (before: number) => number) =>
        setDraft(before => ({ ...(before ?? counted), [id]: next((before ?? counted)[id] ?? 0) })), [counted]);
    const add = useCallback((line: PriceLine, count: number) => change(line.id, before => before + count), [change]);

    const rows = Object.entries(counts).map(([id, count]) => {
        const held = vault?.items.find(item => item.itemId === id);
        return { id, count, held, name: lines.get(id)?.name ?? held?.name ?? id, each: lines.get(id)?.divine ?? held?.divineEach ?? 0 };
    }).sort((one, other) => (other.held?.count ?? 0) * other.each - (one.held?.count ?? 0) * one.each || one.name.localeCompare(other.name));
    const total = rows.reduce((sum, row) => sum + row.count * row.each, 0);

    const save = async () => {
        command.league = league;
        command.items = rows.filter(row => row.count > 0).map(row => Object.assign(new ItemCount(), { itemId: row.id, count: row.count }));
        const result = await command.execute();
        if (result.isSuccess) setDraft(undefined);
        setMessage(result.isSuccess ? 'Count saved.' : result.validationResults[0]?.message ?? 'The count could not be saved. Your numbers are still here; try again.');
    };

    if (!worth.isPerforming && !prices.isPerforming && (prices.data?.length ?? 0) === 0) {
        return <Page title='Worth'><Notice title='Prices come first' actions={<Link to='/prices'>Go to prices</Link>}>The vault is valued with the prices the almanac follows, and it has none yet.</Notice></Page>;
    }
    if (!vault && worth.isPerforming) return <Page title='Worth'><p className='quiet' role='status'>Loading…</p></Page>;
    const last = vault?.history[vault.history.length - 1];
    return (
        <Page title='Worth' lead={`What you own in ${league || 'this league'}, and whether it grew because you earned more or because prices moved.`} actions={<UnitPicker />}>
            {vault && last && (
                <>
                    <Figures>
                        <Figure label='Worth now' value={money.format(vault.divine)} />
                        <Figure label={`Prices since ${formatDateTime(last.at)}`} value={signed(vault.sinceCount)} tone={tone(vault.sinceCount)} />
                        {vault.history.length > 1 && <Figure label='Items at the last count' value={signed(last.fromItems)} tone={tone(last.fromItems)} />}
                        {vault.history.length > 1 && <Figure label='Prices at the last count' value={signed(last.fromPrices)} tone={tone(last.fromPrices)} />}
                    </Figures>
                    <Section title='What changed it' note='Each pair starts where the count before it ended.'><WorthBridge history={vault.history} money={money} /></Section>
                    {vault.history.length > 2 && <Section title='Over time'><TimeChart points={vault.history.map(point => ({ at: point.at, value: point.divine }))} format={money.format} label='Worth of the vault' /></Section>}
                </>
            )}
            <Section title={vault ? 'Count again' : 'Count your vault'} note={vault ? 'Starts from your last count. Change what is different, then save.' : 'Add what you own. The first count is the starting point for every later one.'}>
                <AddItems prices={prices.data ?? []} onAdd={add} />
                {rows.length > 0 && (
                    <div className='table-scroll'>
                        <table className='ledger'>
                            <thead><tr><th>Item</th><th className='r'>Last count</th><th className='r'>Now</th><th className='r'>Each</th><th className='r'>Worth</th><th><span className='sr-only'>Remove</span></th></tr></thead>
                            <tbody>{rows.map(row => (
                                <tr key={row.id}>
                                    <td><Link to={`/prices/${encodeURIComponent(row.id)}`}>{row.name}</Link></td>
                                    <td className='r'>{row.held ? formatWhole(row.held.count) : ''}</td>
                                    <td className='r'><input className='plain' type='number' min='0' max='1000000' step='1' aria-label={`How many ${row.name}`} value={row.count} onChange={event => change(row.id, () => Math.max(0, Math.trunc(Number(event.target.value))))} style={{ width: '7rem', textAlign: 'right' }} /></td>
                                    <td className='r'>{money.format(row.each)}</td>
                                    <td className='r'>{money.format(row.count * row.each)}</td>
                                    <td className='r'>{row.count > 0 && <Button text size='small' label='None left' aria-label={`No ${row.name} left`} onClick={() => change(row.id, () => 0)} />}</td>
                                </tr>
                            ))}</tbody>
                            <tfoot><tr><td colSpan={4}>Total</td><td className='r'>{money.format(total)}</td><td /></tr></tfoot>
                        </table>
                    </div>
                )}
                <div className='bar' style={{ marginTop: '1rem' }}>
                    <Button label='Save this count' disabled={!rows.some(row => row.count > 0)} onClick={() => void save()} />
                    {draft && <Button text label='Start over' onClick={() => { setDraft(undefined); setMessage(''); }} />}
                    <p role='status'>{message}</p>
                </div>
            </Section>
        </Page>
    );
};
