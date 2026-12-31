import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import type { PriceLine } from '../../Market/Prices/Listing/Listing';
import type { Money } from '../../Market/units';
import { failure } from '../../Ui/failure';
import { PriceInput, type RealUnit } from '../../Ui/PriceInput';
import { PlanCosts, useBuyingPrice } from './PlanCosts';
import { PlanCraft, type StepIdea } from './Planning/Planning';
import type { CraftPlan } from './Plans/Plans';

const mostSteps = 12;

interface StepText { key: number; name: string; perTry: string; fixed: boolean; percent: string; tries: string }

const emptyStep = (key: number): StepText => ({ key, name: '', perTry: '1', fixed: false, percent: '', tries: '' });
const textOf = (amount: number) => amount > 0 ? String(amount) : '';
const wholeWithin = (value: number, most: number) => Number.isInteger(value) && value >= 1 && value <= most;
const lineOf = (name: string, prices: PriceLine[]) => prices.find(price => price.name.toLowerCase() === name.trim().toLowerCase());

/** The step with its price, once it is filled in. */
const readStep = (step: StepText, prices: PriceLine[]): StepIdea & { divineEach: number } | undefined => {
    const line = lineOf(step.name, prices);
    const [perTry, percent, tries] = [Number(step.perTry), step.fixed ? 0 : Number(step.percent), step.fixed ? Number(step.tries) : 0];
    const makesSense = wholeWithin(perTry, 1000) && (step.fixed ? wholeWithin(tries, 100_000) : percent >= 0.01 && percent <= 100);
    return line && makesSense ? { itemId: line.id, perTry, percent, tries, divineEach: line.divine } : undefined;
};

interface StepFieldsProps { id: string; step: StepText; number: number; prices: PriceLine[]; money: Money; onChange: (step: StepText) => void; onRemove?: () => void }

const StepFields = ({ id, step, number, prices, money, onChange, onRemove }: StepFieldsProps) => {
    const line = lineOf(step.name, prices);
    const unknown = step.name.trim() !== '' && !line;
    return (
        <li>
            <fieldset className='craft-step'>
                <legend>Step {number}</legend>
                <div className='bar'>
                    <div className='field'><label htmlFor={`${id}-item`}>Material</label><input id={`${id}-item`} className='plain' list='craft-items' required autoComplete='off' value={step.name} aria-describedby={`${id}-price`} onChange={event => onChange({ ...step, name: event.target.value })} style={{ width: '16rem' }} /></div>
                    <div className='field'><label htmlFor={`${id}-each`}>Used per try</label><input id={`${id}-each`} className='plain' type='number' min='1' max='1000' step='1' required value={step.perTry} onChange={event => onChange({ ...step, perTry: event.target.value })} style={{ width: '7rem' }} /></div>
                    <div className='field'><label htmlFor={`${id}-kind`}>How often</label><select id={`${id}-kind`} className='plain' value={step.fixed ? 'fixed' : 'chance'} onChange={event => onChange({ ...step, fixed: event.target.value === 'fixed' })}><option value='chance'>Until it works</option><option value='fixed'>A fixed number of tries</option></select></div>
                    {step.fixed
                        ? <div className='field'><label htmlFor={`${id}-tries`}>Tries</label><input id={`${id}-tries`} className='plain' type='number' min='1' max='100000' step='1' required value={step.tries} onChange={event => onChange({ ...step, tries: event.target.value })} style={{ width: '7rem' }} /></div>
                        : <div className='field'><label htmlFor={`${id}-percent`}>Your chance per try, in percent</label><input id={`${id}-percent`} className='plain' type='number' min='0.01' max='100' step='any' required value={step.percent} onChange={event => onChange({ ...step, percent: event.target.value })} style={{ width: '9rem' }} /></div>}
                    {onRemove && <Button outlined label='Remove' aria-label={`Remove step ${number}`} onClick={onRemove} />}
                </div>
                <p id={`${id}-price`} className='quiet'>{unknown ? 'No price by that name. Choose one from the list.' : line && `${money.format(line.divine)} each, from your prices.`}</p>
            </fieldset>
        </li>
    );
};

interface PlanFormProps { id: string; league: string; prices: PriceLine[]; money: Money; plan?: CraftPlan; onSaved: () => void }

/** Writes a new plan, or changes one that has not started. */
export const PlanForm = ({ id, league, prices, money, plan, onSaved }: PlanFormProps) => {
    const [goal, setGoal] = useState(plan?.goal ?? '');
    const [base, setBase] = useState(textOf(plan?.baseDivine ?? 0));
    const [baseUnit, setBaseUnit] = useState<RealUnit>(plan ? 'divine' : 'exalted');
    const [stop, setStop] = useState(textOf(plan?.stopDivine ?? 0));
    const [stopUnit, setStopUnit] = useState<RealUnit>('divine');
    const [steps, setSteps] = useState<StepText[]>(() => plan
        ? plan.steps.map((step, key) => ({ key, name: step.name, perTry: String(step.perTry), fixed: step.percent <= 0, percent: textOf(step.percent), tries: textOf(step.tries) }))
        : [emptyStep(0)]);
    const [message, setMessage] = useState('');
    const buying = useBuyingPrice(plan?.buyDivine);
    const [command] = PlanCraft.use();
    const read = steps.map(step => readStep(step, prices));
    const ready = read.filter(step => step !== undefined);
    const complete = ready.length === steps.length;
    const shape = { baseDivine: Math.max(0, money.toDivine(Number(base || 0), baseUnit)), stopDivine: Math.max(0, money.toDivine(Number(stop || 0), stopUnit)), steps: ready };
    const change = (next: StepText) => setSteps(steps.map(step => step.key === next.key ? next : step));
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        if (!complete) { setMessage('One of the steps has no price or is not filled in. Choose each material from the list.'); return; }
        const ideas = ready.map(({ itemId, perTry, percent, tries }) => ({ itemId, perTry, percent, tries }));
        const result = await Object.assign(command, { craftId: plan?.id ?? Guid.create(), league, goal, baseDivine: shape.baseDivine, stopDivine: shape.stopDivine, steps: ideas, buyDivine: Math.max(0, money.toDivine(Number(buying.amount || 0), buying.unit)) }).execute();
        setMessage(failure(result));
        if (result.isSuccess) onSaved();
    };
    return (
        <>
            <form onSubmit={event => void submit(event)}>
                <div className='bar'>
                    <div className='field' style={{ flex: '1 1 18rem' }}><label htmlFor={`${id}-goal`}>What you want to make</label><input id={`${id}-goal`} className='plain' required maxLength={120} value={goal} onChange={event => setGoal(event.target.value)} /></div>
                    <PriceInput id={`${id}-base`} label='The base costs (optional)' amount={base} unit={baseUnit} optional onAmount={setBase} onUnit={setBaseUnit} />
                    <PriceInput id={`${id}-stop`} label='Stop at, base included (optional)' amount={stop} unit={stopUnit} optional onAmount={setStop} onUnit={setStopUnit} />
                </div>
                <ul className='plain-list'>
                    {steps.map((step, index) => <StepFields key={step.key} id={`${id}-${step.key}`} step={step} number={index + 1} prices={prices} money={money} onChange={change} onRemove={steps.length > 1 ? () => setSteps(steps.filter(other => other.key !== step.key)) : undefined} />)}
                </ul>
                <div className='bar'>
                    <Button type='submit' label={plan ? 'Save the change' : 'Save this plan'} />
                    {steps.length < mostSteps && <Button outlined label='Add a step' onClick={() => setSteps([...steps, emptyStep(Math.max(...steps.map(step => step.key)) + 1)])} />}
                    {plan && <Button outlined label='Cancel' onClick={onSaved} />}
                </div>
                {message && <p role='alert' className='bad'>{message}</p>}
            </form>
            <PlanCosts id={id} plan={complete ? shape : undefined} money={money} buying={buying} />
        </>
    );
};
