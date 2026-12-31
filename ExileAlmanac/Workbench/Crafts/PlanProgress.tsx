import { Button } from '@cratis/components/Common';
import type { Money } from '../../Market/units';
import { formatAmount, formatChance, formatWhole } from '../../Ui/format';
import { Figure, Figures } from '../../Ui/Page';
import { Notice } from '../../Ui/QueryView';
import type { Craft } from './Listing/Listing';
import type { CraftPlan } from './Plans/Plans';
import { usePlanCost } from './usePlanCost';

interface PlannedMaterial { itemId: string; name: string; perTry: number; count: number }

/** What the plan uses of each material, on average. The same material in two steps is one row, as the log of what was used does not name the step. */
const materialsOf = (plan: CraftPlan) => {
    const materials = new Map<string, PlannedMaterial>();
    plan.steps.forEach(step => {
        const count = step.perTry * (step.percent > 0 ? 100 / step.percent : step.tries);
        const known = materials.get(step.itemId);
        materials.set(step.itemId, known ? { ...known, count: known.count + count } : { itemId: step.itemId, name: step.name, perTry: step.perTry, count });
    });
    return [...materials.values()];
};

/** A craft underway beside its plan. */
export const PlanProgress = ({ craft, plan, money, onUse }: { craft: Craft; plan: CraftPlan; money: Money; onUse: (itemId: string, count: number) => void }) => {
    const { cost } = usePlanCost(plan, craft.spentDivine);
    const over = plan.stopDivine > 0 ? craft.spentDivine - plan.stopDivine : 0;
    const end = Math.max(craft.spentDivine, plan.stopDivine, cost?.ninetyDivine ?? 0) * 1.05;
    const place = (divine: number) => `${100 * divine / end}%`;
    return (
        <div className='craft-costs'>
            {cost && (
                <>
                    <Figures>
                        <Figure label='The plan, on average' value={money.format(cost.expectedDivine)} />
                        <Figure label='9 of 10 stay under' value={money.format(cost.ninetyDivine)} />
                        {plan.stopDivine > 0 && <Figure label='Your limit' value={money.format(plan.stopDivine)} />}
                        {plan.stopDivine > 0 && over <= 1e-9 && <Figure label='Left to the limit' value={money.format(Math.max(0, -over))} />}
                    </Figures>
                    {end > 0 && (
                        <div className='craft-track' aria-hidden='true'>
                            <span className='craft-spent' style={{ width: place(craft.spentDivine) }} />
                            <span className='craft-mark' style={{ left: place(cost.expectedDivine) }} />
                            {plan.stopDivine > 0 && <span className='craft-mark limit' style={{ left: place(plan.stopDivine) }} />}
                        </div>
                    )}
                    <p className='quiet craft-note'>
                        The bar is what you spent, and the light mark is the plan's average{plan.stopDivine > 0 && '; the amber mark is your limit'}. With the chances you typed, {formatChance(cost.withinSpent)} of crafts like this would be done by now.
                    </p>
                </>
            )}
            <div role='status'>
                {over > 1e-9 && <Notice title='Past the limit you set'>You have spent {money.format(over)} more than you meant to. What is spent does not make the next try likelier to work, so weigh only what is still ahead.</Notice>}
            </div>
            <div className='table-scroll'><table className='ledger'>
                <thead><tr><th>Material</th><th className='r'>Used</th><th className='r'>Planned, on average</th><th><span className='sr-only'>Use more</span></th></tr></thead>
                <tbody>{materialsOf(plan).map(material => (
                    <tr key={material.itemId}>
                        <td>{material.name}</td>
                        <td className='r'>{formatWhole(craft.steps.filter(step => step.itemId === material.itemId).reduce((sum, step) => sum + step.count, 0))}</td>
                        <td className='r'>{formatAmount(material.count)}</td>
                        <td><Button outlined size='small' label={`Used ${formatWhole(material.perTry)} more`} aria-label={`Used ${formatWhole(material.perTry)} more ${material.name}`} onClick={() => onUse(material.itemId, material.perTry)} /></td>
                    </tr>
                ))}</tbody>
            </table></div>
        </div>
    );
};
