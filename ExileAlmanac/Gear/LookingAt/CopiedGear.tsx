import { Link } from 'react-router-dom';
import { Section } from '../../Ui/Page';
import { certainTier, useModifierAnswer } from '../../Workbench/Modifiers';
import { OpenSlots } from '../../Workbench/Modifiers/ModifiersPage';
import { formatChange, slotLabels, statLabels } from '../gearLabels';
import type { GearSlot } from '../GearSlot';
import { damageChange } from '../ItemNumbersSummary';
import { TrialOutcome } from '../TrySection';
import { TryItem } from '../Trying/Trying';

export const CopiedModifiers = ({ text, onClose }: { text: string; onClose: () => void }) => {
    const result = useModifierAnswer(text);
    const answer = result?.answer;
    return (
        <>
            {!result && <p role='status' className='quiet'>Checking modifiers…</p>}
            {answer && (answer.lines.length > 0 || answer.slots) && <Section title='Modifiers'>
                {answer.lines.length > 0 && <ul className='plain-list'>{answer.lines.map(line => {
                    const tier = certainTier(answer, line.index);
                    return <li key={line.index}>{line.text}{line.marks && ` (${line.marks})`}{tier && <> <small className='quiet'>{tier}</small></>}</li>;
                })}</ul>}
                {answer.slots && <OpenSlots slots={answer.slots} />}
            </Section>}
            {answer?.status === 'unidentified' && <p className='quiet'>Identify the item and copy it again to see its modifiers.</p>}
            {answer?.status === 'ambiguous' && <p className='quiet'>More than one set of modifiers fits. Ctrl+Alt+C shows the game’s tiers.</p>}
            {result && !answer && <p role='alert' className='bad'>Modifiers could not be checked.</p>}
            <p><Link to='/modifiers' state={{ text }} onClick={onClose}>Tiers and open slots</Link></p>
        </>
    );
};

export const CopiedTrial = ({ text, slot, character, onlyIfFilled }: { text: string; slot: GearSlot; character: string; onlyIfFilled?: boolean }) => {
    const [result] = TryItem.use({ text, slot, character });
    const trial = result.data?.stats ? result.data : undefined;
    // A weapon is held against the one in the main hand. An empty other hand has nothing to compare with.
    if (onlyIfFilled && (!trial || !trial.problem && !trial.replaces)) return null;
    const damage = damageChange(trial?.wornNumbers, trial?.pastedNumbers);
    return (
        <details className='slot-trial'>
            <summary>{slotLabels[slot]}: {trial?.replaces || (trial ? 'nothing noted' : '…')}
                {trial && !trial.problem && <small className='changes'>
                    {damage && <span className={damage.more ? 'good' : 'bad'}>{damage.text}</span>}
                    {trial.stats.map(change => (
                        <span key={change.stat} className={change.after > change.before ? 'good' : 'bad'}>{statLabels[change.stat]} {formatChange(change.stat, change.after - change.before)}</span>
                    ))}
                    {!damage && trial.stats.length === 0 && <span>None of the totals change</span>}
                </small>}
            </summary>
            {!result.isAuthorized || result.hasExceptions || result.isReady && !result.isSuccess ? <p role='alert' className='bad'>Could not compare this slot.</p> :
                !trial ? <p role='status' className='quiet'>Comparing…</p> : trial.problem ? <p className='bad'>{trial.problem}</p> : <TrialOutcome trial={trial} />}
        </details>
    );
};
