import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import type { PriceLine } from '../../Market/Prices/Listing/Listing';
import type { Money } from '../../Market/units';
import { failure } from '../../Ui/failure';
import { formatAmount, formatDateTime, formatWhole, plural } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { AbandonPlan } from './Abandoning/Abandoning';
import { useBuyingPrice, PlanCosts } from './PlanCosts';
import { PlanForm } from './PlanForm';
import type { CraftPlan } from './Plans/Plans';
import { StartCraft } from './Starting/Starting';

/** A plan that has not started. */
export const PlannedCraft = ({ plan, prices, money }: { plan: CraftPlan; prices: PriceLine[]; money: Money }) => {
    const [changing, setChanging] = useState(false);
    const [text, setText] = useState('');
    const [message, setMessage] = useState('');
    const buying = useBuyingPrice(plan.buyDivine);
    const [start] = StartCraft.use();
    const [abandon] = AbandonPlan.use();
    const [confirm] = useConfirmationDialog('Give up this plan?', `The plan for ${plan.goal} is taken off this page. Nothing was spent on it here.`, DialogButtons.YesNo);
    const id = `plan-${String(plan.id)}`;
    const begin = async () => {
        setMessage(failure(await Object.assign(start, { craftId: plan.id, league: plan.league, goal: plan.goal, itemText: text, baseDivine: plan.baseDivine }).execute()));
    };
    const giveUp = async () => {
        if (await confirm() !== DialogResult.Yes) return;
        setMessage(failure(await Object.assign(abandon, { craftId: plan.id }).execute()));
    };
    if (changing) return <Section title={`Change the plan for ${plan.goal}`} note='Saving takes the prices of today.'><PlanForm id={id} league={plan.league} prices={prices} money={money} plan={plan} onSaved={() => setChanging(false)} /></Section>;
    return (
        <Section title={plan.goal} note={`Planned ${formatDateTime(plan.plannedAt)}, at the prices of that moment`}>
            <div className='table-scroll'><table className='ledger'>
                <thead><tr><th>Step</th><th>How often</th><th className='r'>One try</th></tr></thead>
                <tbody>{plan.steps.map((step, index) => (
                    <tr key={index}><td>{index + 1}. {step.perTry > 1 && `${formatWhole(step.perTry)} × `}{step.name}</td><td>{step.percent > 0 ? `until it works, ${formatAmount(step.percent)}% a try` : plural(step.tries, 'try', 'tries')}</td><td className='r'>{money.format(step.perTry * step.divineEach)}</td></tr>
                ))}</tbody>
            </table></div>
            <div className='craft-costs'><PlanCosts id={id} plan={plan} money={money} buying={buying} /></div>
            <div className='field' style={{ marginBottom: '0.9rem' }}><label htmlFor={`${id}-text`}>The base item, copied with Ctrl+C (optional)</label><textarea id={`${id}-text`} className='plain' rows={2} value={text} onChange={event => setText(event.target.value)} /></div>
            <div className='bar'>
                <Button label='Start this craft' onClick={() => void begin()} />
                <Button outlined label='Change the plan' onClick={() => setChanging(true)} />
                <Button outlined label='Give up the plan' onClick={() => void giveUp()} />
            </div>
            {message && <p role='alert' className='bad'>{message}</p>}
        </Section>
    );
};
