import { formatStat, statLabels } from './gearLabels';
import type { ResistanceTotal } from './Resistances/ResistanceTotals';

export const Gap = ({ total }: { total: ResistanceTotal }) => {
    if (typeof total.missing !== 'number') return <span className='quiet'>not known yet</span>;
    if (total.missing > 0) return <span className='bad'>{formatStat(total.element, total.missing)} short</span>;
    return <span className='good'>{total.missing === 0 ? 'at the maximum' : `${formatStat(total.element, -total.missing)} to spare`}</span>;
};

/** The four resistances against their maximum. */
export const ResistanceTable = ({ resistances }: { resistances: ResistanceTotal[] }) => (
    <div className='table-scroll'>
        <table className='ledger'>
            <thead><tr><th>Resistance</th><th className='r'>Total</th><th className='r'>Maximum</th><th className='r'>Gap</th><th className='r'>From gear</th><th className='r'>From elsewhere</th></tr></thead>
            <tbody>{resistances.map(total => {
                const known = typeof total.fromElsewhere === 'number';
                return (
                    <tr key={total.element}>
                        <td>{statLabels[total.element]}</td>
                        <td className='r'>{known ? <strong>{formatStat(total.element, total.total)}</strong> : <span className='quiet'>?</span>}</td>
                        <td className='r'>{formatStat(total.element, total.maximum)}</td>
                        <td className='r'><Gap total={total} /></td>
                        <td className='r'>{formatStat(total.element, total.fromGear)}</td>
                        <td className='r'>{known ? formatStat(total.element, total.fromElsewhere!) : <span className='quiet'>?</span>}</td>
                    </tr>
                );
            })}</tbody>
        </table>
    </div>
);
