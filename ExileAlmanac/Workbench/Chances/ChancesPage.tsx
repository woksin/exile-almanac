import { useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { formatAmount, formatChance, formatWhole, plural } from '../../Ui/format';
import { Figure, Figures, Page, Section } from '../../Ui/Page';
import { Notice } from '../../Ui/QueryView';
import { useLastAnswer } from '../../Ui/useLastAnswer';
import { useSettled } from '../../Ui/useSettled';
import { OutcomeChart } from './OutcomeChart';
import { Luck } from './WorkingOut/Luck';
import { WorkOut, type ChanceAnswer } from './WorkingOut/WorkingOut';

const mostTries = 100_000;
const leastPercent = 0.0001;

interface Question { percent: number; tries?: number; wanted: number; got?: number }

const wholeBetween = (text: string, low: number, high: number) => {
    const value = Number(text);
    return text.trim() !== '' && Number.isInteger(value) && value >= low && value <= high ? value : undefined;
};

const problemOf = (percent: string, tries: string, wanted: string, got: string) => {
    if (percent && !(Number(percent) >= leastPercent && Number(percent) <= 100)) return 'The chance must be above 0 and at most 100 percent.';
    if (tries && wholeBetween(tries, 1, mostTries) === undefined) return `The number of tries must be a whole number from 1 to ${formatWhole(mostTries)}.`;
    if (wanted && wholeBetween(wanted, 1, mostTries) === undefined) return 'How many you want must be a whole number from 1.';
    if (got && wholeBetween(got, 0, tries ? Number(tries) : mostTries) === undefined) return 'You cannot get more than one from each try.';
    return '';
};

const LuckNote = ({ answer, got }: { answer: ChanceAnswer; got: number }) => {
    const fewer = `${formatChance(answer.gotOrFewer)} of series like this give ${formatWhole(got)} or fewer`;
    const more = `${formatChance(answer.gotOrMore)} of series like this give ${formatWhole(got)} or more`;
    const words = {
        [Luck.ordinary]: ['Nothing out of the ordinary', `${fewer}, and ${more}.`],
        [Luck.unlucky]: ['Unlucky, but it happens', `${fewer}.`],
        [Luck.veryUnlucky]: ['Very unlucky', `${fewer}. It can also mean that the real chance is lower than the one you typed.`],
        [Luck.lucky]: ['Lucky', `${more}.`],
        [Luck.veryLucky]: ['Very lucky', `${more}. It can also mean that the real chance is higher than the one you typed.`]
    }[answer.luck];
    return <Section title='What you got'><Notice title={words[0]}>{words[1]} It says nothing about the next try.</Notice></Section>;
};

const Answer = ({ answer, question }: { answer: ChanceAnswer; question: Question }) => (
    <>
        <Section title='How many tries for at least one'>
            <Figures>
                <Figure label='As likely as not (50%)' value={plural(answer.halfTries, 'try', 'tries')} />
                <Figure label='9 times in 10 (90%)' value={plural(answer.ninetyTries, 'try', 'tries')} />
                <Figure label='99 times in 100 (99%)' value={plural(answer.ninetyNineTries, 'try', 'tries')} />
            </Figures>
        </Section>
        {question.tries !== undefined && (
            <Section title={`In ${plural(question.tries, 'try', 'tries')}`}>
                <Figures>
                    <Figure label={`At least ${formatWhole(question.wanted)}`} value={formatChance(answer.atLeastWanted)} />
                    {question.wanted > 1 && <Figure label='At least one' value={formatChance(answer.atLeastOne)} />}
                    <Figure label='None at all' value={formatChance(1 - answer.atLeastOne)} />
                    <Figure label='On average' value={formatAmount(answer.expected)} />
                </Figures>
                <OutcomeChart bars={answer.bars} wanted={question.wanted} got={question.got} />
            </Section>
        )}
        {question.tries !== undefined && question.got !== undefined && <LuckNote answer={answer} got={question.got} />}
    </>
);

const Calculator = ({ given, item }: { given: string; item: string }) => {
    const [percent, setPercent] = useState(given);
    const [tries, setTries] = useState('');
    const [wanted, setWanted] = useState('1');
    const [got, setGot] = useState('');
    const problem = problemOf(percent, tries, wanted, got);
    const typed: Question | null = percent && !problem ? {
        percent: Number(percent), tries: tries ? Number(tries) : undefined, wanted: Number(wanted || 1), got: got ? Number(got) : undefined
    } : null;
    const settled = useSettled(JSON.stringify(typed));
    const question = JSON.parse(settled) as Question | null;
    const [result] = WorkOut.when(question !== null).use({ percent: question?.percent ?? 1, tries: question?.tries ?? 1, wanted: question?.wanted ?? 1, got: question?.got ?? 0 });
    // The question is kept with its answer, so a new question is never shown beside an old answer.
    const answered = useLastAnswer(question && result.data?.bars ? result.data : undefined);
    const current = question && result.data?.bars ? question : undefined;
    const asked = useLastAnswer(current ? settled : undefined);
    return (
        <>
            <div className='bar'>
                <div className='field'><label htmlFor='chance-percent'>Chance of one try, in percent</label><input id='chance-percent' className='plain' type='number' min={leastPercent} max='100' step='any' value={percent} onChange={event => setPercent(event.target.value)} style={{ width: '12rem' }} /></div>
                <div className='field'><label htmlFor='chance-tries'>Number of tries</label><input id='chance-tries' className='plain' type='number' min='1' max={mostTries} step='1' value={tries} onChange={event => setTries(event.target.value)} style={{ width: '9rem' }} /></div>
                <div className='field'><label htmlFor='chance-wanted'>How many you want</label><input id='chance-wanted' className='plain' type='number' min='1' step='1' value={wanted} onChange={event => setWanted(event.target.value)} style={{ width: '9rem' }} /></div>
                <div className='field'><label htmlFor='chance-got'>How many you got (optional)</label><input id='chance-got' className='plain' type='number' min='0' step='1' value={got} onChange={event => setGot(event.target.value)} style={{ width: '12rem' }} /></div>
            </div>
            {item && percent === given && <p className='quiet'>The chance is what your own <Link to='/drops'>drop log</Link> shows for {item}, with one map as one try. The true rate lies in a range around it, so read the answer as a rough guide.</p>}
            {problem && <p role='alert' className='bad'>{problem}</p>}
            {result.hasExceptions && !problem && <Notice title='This could not be worked out' failed>Check that the almanac is running, then reload the page.</Notice>}
            {typed && !result.hasExceptions && answered && asked && <Answer answer={answered} question={JSON.parse(asked) as Question} />}
            {!percent && <Notice title='Type a chance to begin'>For 1 in 20, type 5. Add a number of tries to see how likely it is to get what you want.</Notice>}
        </>
    );
};

export const ChancesPage = () => {
    const [search] = useSearchParams();
    const given = search.get('percent') ?? '';
    const percent = Number(given) >= leastPercent && Number(given) <= 100 ? given.trim() : '';
    return (
        <Page title='Chances' lead='What a chance comes to over many tries. You give the chance; the almanac does not know the odds in the game.'>
            <Calculator key={search.toString()} given={percent} item={percent && (search.get('item') ?? '')} />
            <Section title='Every try stands alone'>
                <p className='lead-text'>A try does not know about the ones before it. After fifty misses the next try has the same chance as the first, and a success is never due. The numbers here are only right when the chance is the same every time.</p>
            </Section>
        </Page>
    );
};
