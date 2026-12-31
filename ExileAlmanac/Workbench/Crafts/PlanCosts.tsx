import { useState } from 'react';
import type { Money } from '../../Market/units';
import { formatChance } from '../../Ui/format';
import { Figure, Figures } from '../../Ui/Page';
import { PriceInput, type RealUnit } from '../../Ui/PriceInput';
import { Notice } from '../../Ui/QueryView';
import { useSettled } from '../../Ui/useSettled';
import { usePlanCost, type PlanShape } from './usePlanCost';

/** What a plan may cost before it starts, beside what the finished item costs to buy. Without a plan it says what is missing. */
export const PlanCosts = ({ id, plan, money }: { id: string; plan?: PlanShape; money: Money }) => {
    const [amount, setAmount] = useState('');
    const [unit, setUnit] = useState<RealUnit>('divine');
    const settled = JSON.parse(useSettled(JSON.stringify({ plan, buy: Math.max(0, money.toDivine(Number(amount || 0), unit)) }))) as { plan?: PlanShape; buy: number };
    // The answer holds two shares: done within the limit, and done for an amount spent. Before the start that amount is the buying price.
    const { cost, failed } = usePlanCost(settled.plan, settled.buy);
    if (failed) return <Notice title='The cost could not be worked out' failed>Check that the almanac is running, then reload the page.</Notice>;
    const limit = settled.plan?.stopDivine ?? 0;
    const saved = settled.buy - (cost?.expectedDivine ?? 0);
    return (
        <>
            {!plan && <p className='quiet craft-note'>The cost appears here when every step has a material and a chance or a number of tries.</p>}
            {plan && !cost && <p className='quiet' role='status'>Working out the cost…</p>}
            {plan && cost && (
                <>
                    <Figures>
                        <Figure label='Cost on average' value={money.format(cost.expectedDivine)} />
                        <Figure label='Half stay under' value={money.format(cost.halfDivine)} />
                        <Figure label='9 of 10 stay under' value={money.format(cost.ninetyDivine)} />
                        {limit > 0 && <Figure label={`Done within your limit of ${money.format(limit)}`} value={formatChance(cost.withinLimit)} />}
                    </Figures>
                    <p className='quiet craft-note'>The chances are the numbers you typed; the almanac does not know the odds in the game. This counts on repeating each step until it works, with the same chance every time, and on a failed try costing only what it used. If a failure can ruin the item, the real cost is higher.</p>
                </>
            )}
            <div className='bar'><PriceInput id={`${id}-buy`} label='What the finished item costs to buy (optional)' amount={amount} unit={unit} optional onAmount={setAmount} onUnit={setUnit} /></div>
            {plan && cost && settled.buy > 0 && (
                <p className='craft-note' role='status'>
                    On average, crafting costs {money.format(Math.abs(saved))} {saved >= 0 ? 'less' : 'more'} than buying. {formatChance(cost.withinSpent)} of crafts like this are done for the buying price or less.
                </p>
            )}
        </>
    );
};
