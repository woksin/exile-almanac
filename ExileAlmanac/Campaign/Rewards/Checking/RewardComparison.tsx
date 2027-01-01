import { Link } from 'react-router-dom';
import { Section } from '../../../Ui/Page';
import { Notice, QueryView } from '../../../Ui/QueryView';
import { MyRewardChecklists } from './Checking';
import { RewardState } from './RewardState';

export const RewardComparison = () => {
    const [result] = MyRewardChecklists.use();
    return (
        <Section title='Permanent rewards' note={<><Link to='/rewards'>Open the checklist</Link> to see what each reward gives or tick it. Being there does not mean you took it.</>}>
            <QueryView result={result} empty={<Notice title='No characters yet'>Choose which characters are yours on the <Link to='/log'>Game log page</Link>.</Notice>}>
                {lists => <div className='table-scroll'><table className='ledger'>
                    <thead><tr><th scope='col'>Reward</th><th scope='col'>Where</th>{lists.map(list => <th key={list.id} scope='col'>{list.id}</th>)}</tr></thead>
                    <tbody>{lists[0].rows.map((row, index) => (
                        <tr key={row.id}>
                            <th scope='row'>{row.gives ?? 'Choice'} · {row.how}</th>
                            <td>Act {row.act}, {row.areaName}</td>
                            {lists.map(list => {
                                const checked = list.rows[index];
                                return <td key={list.id} className={checked.state === RewardState.visited ? 'missing' : 'quiet'}>{checked.guessed ? 'Taken (guess)' : checked.state === RewardState.taken ? 'Taken' : checked.state === RewardState.visited ? 'You were there' : ''}</td>;
                            })}
                        </tr>
                    ))}</tbody>
                </table></div>}
            </QueryView>
        </Section>
    );
};
