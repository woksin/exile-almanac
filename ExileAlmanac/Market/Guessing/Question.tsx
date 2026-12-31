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

const RealPrice = ({ line, money }: { line: PriceLine; money: Money }) => (
    <li>
        <strong>{line.name}</strong>
        <span>{money.format(line.divine)}</span>
        <span className='guess-week'><Spark values={line.week} /> {formatPercent(line.weekChange)} in 7 days</span>
        <span className='quiet'><Traded line={line} /></span>
    </li>
);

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
        const step = { ArrowDown: 1, ArrowRight: 1, ArrowUp: -1, ArrowLeft: -1 }[event.key];
        if (!step) return;
        event.preventDefault();
        const buttons = [...choiceList.current?.querySelectorAll('button') ?? []];
        const current = buttons.findIndex(button => button === document.activeElement);
        const next = current < 0 ? (step > 0 ? 0 : buttons.length - 1) : (current + step + buttons.length) % buttons.length;
        buttons[next]?.focus();
    };

    const markOf = (choice: number) => {
        if (!answered) return '';
        if (isRight(question, choice)) return choice === chosen ? '✓ Your answer, right' : '✓ Right answer';
        return choice === chosen ? '✗ Your answer' : '';
    };

    const wrongBy = answered && !comparing && !isRight(question, chosen) ? ` Your range was at least ${formatAmount(question.timesOff[chosen])} times off.` : '';
    return (
        <section className='section guess' aria-labelledby={`${aboutId}-title`} onKeyDown={press}>
            <p className='quiet'>Question {number} of {of}</p>
            <h2 id={`${aboutId}-title`} ref={heading} tabIndex={-1} aria-describedby={comparing ? undefined : aboutId}>
                {comparing ? 'Which is worth more?' : `How many of these for one ${question.second.name}?`}
            </h2>
            {!comparing && <p id={aboutId} className='guess-good'>{question.first.name} <small>{categoryLabel(question.first.category)}</small></p>}
            <ol ref={choiceList} className='guess-choices'>
                {choices.map((choice, index) => {
                    const mark = markOf(index);
                    return (
                        <li key={choice}>
                            <button type='button' className={mark && (isRight(question, index) ? 'right' : 'wrong')} disabled={answered} onClick={() => setChosen(index)}>
                                <kbd aria-hidden='true'>{index + 1}</kbd>
                                <span>{choice}{comparing && <small>{categoryLabel((index === 0 ? question.first : question.second).category)}</small>}</span>
                                {mark && <em>{mark}</em>}
                            </button>
                        </li>
                    );
                })}
            </ol>
            <p role='status' className='guess-result'>{answered && `${isRight(question, chosen) ? 'Right.' : 'Not this time.'} ${answerOf(question)}${wrongBy}`}</p>
            {answered ? (
                <>
                    <ul className='guess-prices'>
                        <RealPrice line={question.first} money={money} />
                        <RealPrice line={question.second} money={money} />
                    </ul>
                    <Button autoFocus label={number === of ? 'See how it went' : 'Next'} onClick={() => onNext(chosen)} />
                </>
            ) : <p className='quiet'>Press 1 to {choices.length}, or use the arrow keys and Enter.</p>}
        </section>
    );
};
