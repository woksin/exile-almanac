import { plural } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { QueryView } from '../../Ui/QueryView';
import { categoryLabel } from '../categories';
import { JudgementChange } from './Judging/JudgementChange';
import { JudgedCategories, type CategoryJudgement } from './Judging/Judging';

const fewestInHalf = 10;

const changeText = ({ change, answers, earlier, earlierRight, later, laterRight }: CategoryJudgement) => {
    if (change === JudgementChange.tooFewAnswers) return `Too few answers to compare (${answers} of ${fewestInHalf * 2})`;
    const halves = `${earlierRight} of ${earlier} right before, ${laterRight} of ${later} since`;
    if (change === JudgementChange.better) return `Better: ${halves}`;
    if (change === JudgementChange.worse) return `Worse: ${halves}`;
    return `About the same: ${halves}`;
};

/** What the player misjudges most, over every round. */
export const Judgements = () => {
    const [categories] = JudgedCategories.use();
    return (
        <Section title='What you misjudge most' note='Every finished round, in every league.'>
            <QueryView result={categories} empty={<p className='quiet'>Finish a round and the categories you had wrong are listed here.</p>}>
                {rows => {
                    const canCompare = rows.some(row => row.change !== JudgementChange.tooFewAnswers);
                    return <>
                        <div className='table-scroll'>
                            <table className='ledger'>
                                <thead><tr><th>Category</th><th className='r'>Right</th>{canCompare && <th>Your earlier answers against your later ones</th>}</tr></thead>
                                <tbody>
                                    {rows.map(row => (
                                        <tr key={row.id}>
                                            <td>{categoryLabel(row.id)}</td>
                                            <td className='r'>{row.right} of {row.answers}</td>
                                            {canCompare && <td className={row.change === JudgementChange.tooFewAnswers ? 'quiet' : undefined}>{changeText(row)}</td>}
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                        </div>
                        <p className='quiet'>A question about two categories counts for both. {canCompare ? `With ${plural(fewestInHalf, 'answer')} on each side, a difference can still be luck.` : `From ${plural(fewestInHalf * 2, 'answer')} in a category you also see whether you got better.`}</p>
                    </>;
                }}
            </QueryView>
        </Section>
    );
};
