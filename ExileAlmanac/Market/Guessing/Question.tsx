import { useEffect, useId, useRef, useState, type KeyboardEvent } from 'react';
import { Button } from '@cratis/components/Common';
import { formatAmount, formatPercent, formatWhole } from '../../Ui/format';
import { Spark } from '../../Ui/Spark';
import { categoryLabel } from '../categories';
import type { PriceLine } from '../Prices/Listing/Listing';
import type { Money } from '../units';
import type { PriceQuestion } from './Drawing/Drawing';
import { QuestionKind } from './QuestionKind';
import { answerOf, choicesOf, isRight } from './questions';

const Traded = ({ line }: { line: PriceLine }) => {
    const each = line.volume / line.divine;
    return <>About {each >= 100 ? formatWhole(each) : formatAmount(each)} traded an hour</>;
};

/** Every price is kept in Divine Orbs, so their own never moves. */
const isDivine = (line: PriceLine) => line.divine === 1 && line.weekChange === 0;

const RealPrice = ({ line, money }: { line: PriceLine; money: Money }) => (
    <li>
        <strong>{line.name}</strong>
        <span>{money.format(line.divine)}</span>
        {!isDivine(line) && <span className='guess-week'><Spark values={line.week} /> {formatPercent(line.weekChange)} in 7 days</span>}
        <span className='quiet'><Traded line={line} /></span>
    </li>
);

const markOf = (right: boolean, isChosen: boolean) => {
    if (right) return isChosen ? '✓ Your answer, right' : '✓ Right answer';
    return isChosen ? '✗ Your answer' : '';
};

const Choice = ({ question, index, text, chosen, onChoose }: { question: PriceQuestion; index: number; text: string; chosen?: number; onChoose: (index: number) => void }) => {
    const right = isRight(question, index);
    const mark = chosen === undefined ? '' : markOf(right, index === chosen);
    const good = index === 0 ? question.first : question.second;
    return (
        <li>
            <button type='button' className={mark && (right ? 'right' : 'wrong')} disabled={chosen !== undefined} onClick={() => onChoose(index)}>
                <kbd aria-hidden='true'>{index + 1}</kbd>
                <span>{text}{question.kind === QuestionKind.worthMore && <small>{categoryLabel(good.category)}</small>}</span>
                {mark && <em>{mark}</em>}
            </button>
        </li>
    );
};

const steps: Record<string, number | undefined> = { ArrowDown: 1, ArrowRight: 1, ArrowUp: -1, ArrowLeft: -1 };

/** Moves the focus along the choices; from outside them it goes to the first or the last. */
const moveFocus = (list: HTMLElement | null, step: number) => {
    const buttons = [...list?.querySelectorAll('button') ?? []];
    const current = buttons.findIndex(button => button === document.activeElement);
    const from = current < 0 && step < 0 ? 0 : current;
    buttons[(from + step + buttons.length) % buttons.length]?.focus();
};

const resultOf = (question: PriceQuestion, chosen: number) => {
    if (isRight(question, chosen)) return `Right. ${answerOf(question)}`;
    const wrongBy = question.kind === QuestionKind.howMany ? ` Your range was at least ${formatAmount(question.timesOff[chosen])} times off.` : '';
    return `Not this time. ${answerOf(question)}${wrongBy}`;
};

interface QuestionProps {
    question: PriceQuestion;
    number: number;
    of: number;
    money: Money;
    onNext: (chosen: number) => void;
}

/** One question: choose, see the real price, go on. */
export const Question = ({ question, number, of, money, onNext }: QuestionProps) => {
    const [chosen, setChosen] = useState<number>();
    const heading = useRef<HTMLHeadingElement>(null);
    const choiceList = useRef<HTMLOListElement>(null);
    const aboutId = useId();
    const choices = choicesOf(question);
    const comparing = question.kind === QuestionKind.worthMore;
    const answered = chosen !== undefined;
    useEffect(() => heading.current?.focus(), []);

    const press = (event: KeyboardEvent) => {
        if (answered || event.altKey || event.ctrlKey || event.metaKey) return;
        const digit = Number(event.key);
        if (digit >= 1 && digit <= choices.length) { event.preventDefault(); setChosen(digit - 1); return; }
        const step = steps[event.key];
        if (!step) return;
        event.preventDefault();
        moveFocus(choiceList.current, step);
    };

    return (
        <section className='section guess' aria-labelledby={`${aboutId}-title`} onKeyDown={press}>
            <p className='quiet'>Question {number} of {of}</p>
            <h2 id={`${aboutId}-title`} ref={heading} tabIndex={-1} aria-describedby={comparing ? undefined : aboutId}>
                {comparing ? 'Which is worth more?' : `How many of these for one ${question.second.name}?`}
            </h2>
            {!comparing && <p id={aboutId} className='guess-good'>{question.first.name} <small>{categoryLabel(question.first.category)}</small></p>}
            <ol ref={choiceList} className='guess-choices'>
                {choices.map((text, index) => <Choice key={text} question={question} index={index} text={text} chosen={chosen} onChoose={setChosen} />)}
            </ol>
            <p role='status' className='guess-result'>{answered && resultOf(question, chosen)}</p>
            {answered ? (
                <>
                    <ul className='guess-prices'>
                        <RealPrice line={question.first} money={money} />
                        <RealPrice line={question.second} money={money} />
                    </ul>
                    <Button autoFocus label={number === of ? 'See how it went' : 'Next'} onClick={() => onNext(chosen)} />
                </>
            ) : <p className='quiet'>Press 1 {choices.length === 2 ? 'or' : 'to'} {choices.length}, or use the arrow keys and Enter.</p>}
        </section>
    );
};
