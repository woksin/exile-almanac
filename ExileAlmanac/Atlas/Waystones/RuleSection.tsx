import { useState, type Ref } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { AddWaystoneRule } from './Adding/Adding';
import { AllWaystoneRules, type WaystoneRule } from './Listing/Listing';
import { RemoveWaystoneRule } from './Removing/Removing';
import { WaystoneWish } from './WaystoneWish';

export interface RuleDraft { wish: WaystoneWish; text: string; min: string; max: string; reason: string }

const range = ({ min, max }: WaystoneRule) => {
    const low = typeof min === 'number';
    const high = typeof max === 'number';
    if (low && high) return min === max ? `exactly ${min}` : `${min} to ${max}`;
    if (low) return `${min} or more`;
    return high ? `${max} or less` : '';
};

const numberOf = (value: string) => value.trim() === '' ? undefined : Number(value);

interface RuleSectionProps { rules: ReturnType<typeof AllWaystoneRules.use>[0]; draft: RuleDraft; onDraft: (draft: RuleDraft) => void; textField: Ref<HTMLInputElement> }

/** The player's own rules, and the form that adds one. */
export const RuleSection = ({ rules, draft, onDraft, textField }: RuleSectionProps) => {
    const [message, setMessage] = useState('');
    const [listMessage, setListMessage] = useState('');
    const [add] = AddWaystoneRule.use();
    const [remove] = RemoveWaystoneRule.use();
    const change = (part: Partial<RuleDraft>) => onDraft({ ...draft, ...part });
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(add, { ruleId: Guid.create(), wish: draft.wish, text: draft.text, min: numberOf(draft.min), max: numberOf(draft.max), reason: draft.reason }).execute();
        setMessage(failure(result));
        if (result.isSuccess) onDraft({ wish: draft.wish, text: '', min: '', max: '', reason: '' });
    };
    const list = (title: string, wish: WaystoneWish, all: WaystoneRule[]) => {
        const own = all.filter(rule => rule.wish === wish);
        return own.length > 0 && (
            <div className='rule-list'>
                <h3>{title}</h3>
                <ul>{own.map(rule => (
                    <li key={String(rule.id)} className={`stone-line ${wish === WaystoneWish.avoid ? 'avoid' : 'look'}`}>
                        <div><span>{rule.text}</span>{range(rule) && <strong className='num'>, {range(rule)}</strong>}{rule.reason && <p className='quiet'>{rule.reason}</p>}</div>
                        <Button text size='small' label='Remove' aria-label={`Remove the rule about ${rule.text}`} onClick={() => void Object.assign(remove, { ruleId: rule.id }).execute().then(result => setListMessage(failure(result)))} />
                    </li>
                ))}</ul>
            </div>
        );
    };
    return (
        <div className='columns'>
            <Section title='Your rules' note='Each one weighs the same.'>
                <QueryView result={rules} empty={<Notice title='No rules yet'>Paste a waystone and choose Make a rule next to a modifier, or write one in the form.</Notice>}>
                    {all => <>{list('Avoid', WaystoneWish.avoid, all)}{list('Look for', WaystoneWish.lookFor, all)}</>}
                </QueryView>
                {listMessage && <p role='alert' className='bad'>{listMessage}</p>}
            </Section>
            <Section title='Add a rule'>
                <form className='rule-form' onSubmit={event => void submit(event)}>
                    <fieldset>
                        <legend className='sr'>What to do</legend>
                        <label><input type='radio' name='wish' checked={draft.wish === WaystoneWish.avoid} onChange={() => change({ wish: WaystoneWish.avoid })} /> Avoid</label>
                        <label><input type='radio' name='wish' checked={draft.wish === WaystoneWish.lookFor} onChange={() => change({ wish: WaystoneWish.lookFor })} /> Look for</label>
                    </fieldset>
                    <div className='field'>
                        <label htmlFor='rule-text'>Words from the modifier</label>
                        <input id='rule-text' ref={textField} className='plain' required maxLength={200} aria-describedby='rule-help' value={draft.text} onChange={event => change({ text: event.target.value })} />
                        <p id='rule-help' className='quiet'># stands for any number. To compare the number, fill in the fields below. The first number in the line counts.</p>
                    </div>
                    <div className='rule-range'>
                        <div className='field'><label htmlFor='rule-min'>At least (optional)</label><input id='rule-min' className='plain' type='number' step='any' value={draft.min} onChange={event => change({ min: event.target.value })} /></div>
                        <div className='field'><label htmlFor='rule-max'>At most (optional)</label><input id='rule-max' className='plain' type='number' step='any' value={draft.max} onChange={event => change({ max: event.target.value })} /></div>
                    </div>
                    <div className='field'><label htmlFor='rule-reason'>Why (optional)</label><textarea id='rule-reason' className='plain' rows={2} maxLength={300} value={draft.reason} onChange={event => change({ reason: event.target.value })} /></div>
                    <div className='page-actions'><Button type='submit' label='Add rule' /></div>
                    {message && <p role='alert' className='bad'>{message}</p>}
                </form>
            </Section>
        </div>
    );
};
