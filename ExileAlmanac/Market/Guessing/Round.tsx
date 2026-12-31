import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { formatAmount, formatDateTime } from '../../Ui/format';
import { categoryLabel } from '../categories';
import type { PriceLine } from '../Prices/Listing/Listing';
import { moneyFrom, useUnit, type Money } from '../units';
import type { PriceQuestion, PriceRound } from './Drawing/Drawing';
import { FinishPriceRound } from './Finishing/Finishing';
import { Question } from './Question';
import { answerOf, choicesOf, isRight } from './questions';

interface Miss { question: PriceQuestion; chosen: number }

const timesOff = ({ question, chosen }: Miss) => question.timesOff[chosen];

const missesByCategory = (round: PriceRound, chosen: number[]) => {
    const groups = new Map<string, Miss[]>();
    round.questions.forEach((question, index) => {
        if (isRight(question, chosen[index])) return;
        const about = question.categories.map(categoryLabel).join(' and ');
        groups.set(about, [...groups.get(about) ?? [], { question, chosen: chosen[index] }]);
    });
    return [...groups].map(([about, misses]) => ({ about, misses: misses.sort((one, other) => timesOff(other) - timesOff(one)) }))
        .sort((one, other) => timesOff(other.misses[0]) - timesOff(one.misses[0]));
};

const PriceLink = ({ line, money }: { line: PriceLine; money: Money }) => <><Link to={`/prices/${line.id}`}>{line.name}</Link> {money.format(line.divine)}</>;

const Summary = ({ round, chosen, money, problem, onRetry, onAgain }: {
    round: PriceRound; chosen: number[]; money: Money; problem: string; onRetry: () => void; onAgain: () => void;
}) => {
    const heading = useRef<HTMLHeadingElement>(null);
    useEffect(() => heading.current?.focus(), []);
    const groups = missesByCategory(round, chosen);
    const right = round.questions.filter((question, index) => isRight(question, chosen[index])).length;
    return (
        <section className='section guess' aria-labelledby='guess-summary'>
            <h2 id='guess-summary' ref={heading} tabIndex={-1}>{right} of {round.questions.length} right</h2>
            {problem && <div role='alert'><p>{problem}</p><Button outlined label='Try to keep it again' onClick={onRetry} /></div>}
            {groups.length === 0 ? <p>Nothing was wrong this time.</p> : <p>What you had wrong, the furthest off first.</p>}
            {groups.map(({ about, misses }) => (
                <div key={about}>
                    <h3>{about}</h3>
                    <ul className='guess-misses'>
                        {misses.map(miss => (
                            <li key={`${miss.question.first.id}-${miss.question.second.id}`}>
                                <p>{answerOf(miss.question)}</p>
                                <p className='quiet'>You said: {choicesOf(miss.question)[miss.chosen]}. {miss.question.edges.length > 0 ? 'At least ' : ''}{formatAmount(timesOff(miss))} times off.</p>
                                <p className='quiet'><PriceLink line={miss.question.first} money={money} />, <PriceLink line={miss.question.second} money={money} /></p>
                            </li>
                        ))}
                    </ul>
                </div>
            ))}
            <Button label='Play another round' onClick={onAgain} />
        </section>
    );
};

/** Ten questions and what came of them. The round is held from the start, so its prices stay as they were drawn. */
export const Round = ({ round: drawn, onAgain, onStop, onDone }: { round: PriceRound; onAgain: () => void; onStop: () => void; onDone: () => void }) => {
    const [round] = useState(drawn);
    const [roundId] = useState(() => Guid.create());
    const [chosen, setChosen] = useState<number[]>([]);
    const [problem, setProblem] = useState('');
    const [unit] = useUnit();
    const [command] = FinishPriceRound.use();
    const money = moneyFrom(round.orbs, unit);

    const keep = async (answers: number[]) => {
        const good = (line: PriceLine) => ({ itemId: line.id, name: line.name, category: line.category, divine: line.divine });
        Object.assign(command, {
            roundId, league: round.league, pricedAt: round.pricedAt,
            guesses: round.questions.map(({ kind, first, second, edges }, index) => ({ kind, first: good(first), second: good(second), edges, chosen: answers[index] }))
        });
        setProblem(failure(await command.execute()));
    };
    const next = (choice: number) => {
        const answers = [...chosen, choice];
        setChosen(answers);
        if (answers.length < round.questions.length) return;
        onDone();
        void keep(answers);
    };

    const question = round.questions[chosen.length];
    return (
        <>
            {question
                ? <Question key={chosen.length} question={question} number={chosen.length + 1} of={round.questions.length} money={money} onNext={next} />
                : <Summary round={round} chosen={chosen} money={money} problem={problem} onRetry={() => void keep(chosen)} onAgain={onAgain} />}
            <p className='guess-source quiet'>
                Prices are from {round.pricedAt ? formatDateTime(round.pricedAt) : 'the last hour read'}, league {round.league}. They stay the same through the round.
                {question && <Button text size='small' label='Stop this round' onClick={onStop} />}
            </p>
        </>
    );
};
