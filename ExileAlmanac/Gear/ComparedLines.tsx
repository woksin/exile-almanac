import type { ComparedLine } from './Comparing/Comparing';
import { formatDifference } from './gearLabels';

const difference = (line: ComparedLine) => {
    if (line.first === line.second) return '';
    if (typeof line.difference === 'number' && line.difference !== 0) return formatDifference(line.difference);
    return 'differs';
};

/** Two items line by line. Rows that differ are marked; which one is better is for the player to say. */
export const ComparedLines = ({ first, second, lines }: { first: string; second: string; lines: ComparedLine[] }) => (
    <div className='table-scroll'>
        <table className='ledger'>
            <thead><tr><th>{first}</th><th>{second}</th><th className='r'>Difference</th></tr></thead>
            <tbody>{lines.map(line => (
                <tr key={line.stat} className={line.first === line.second ? undefined : 'differs'}>
                    <td>{line.first || <span className='quiet'>Not on this item</span>}</td>
                    <td>{line.second || <span className='quiet'>Not on this item</span>}</td>
                    <td className='r'>{difference(line)}</td>
                </tr>
            ))}</tbody>
        </table>
    </div>
);
