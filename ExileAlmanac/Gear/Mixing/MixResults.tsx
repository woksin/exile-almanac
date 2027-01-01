import { Link } from 'react-router-dom';
import { plural } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { Notice } from '../../Ui/QueryView';
import { formatStat, slotLabels, statLabels } from '../gearLabels';
import { GearStat } from '../Reading/GearStat';
import type { GearMix, MixOption, MixPiece } from './GearMix';

const Piece = ({ piece }: { piece: MixPiece }) => <>
    <Link to={`/items?search=${encodeURIComponent(piece.name)}#item-${String(piece.id)}`}>{piece.name}</Link>{piece.wornBy && ` (worn by ${piece.wornBy})`}
</>;

const Mix = ({ option, gearOnly }: { option: MixOption; gearOnly: boolean }) => (
    <article className='offer mix-option'>
        <h3>{option.swaps.length ? `Change ${plural(option.swaps.length, 'piece')}` : 'Keep what you wear'}</h3>
        {option.swaps.length > 0 && <ul className='plain-list'>{option.swaps.map(swap => <li key={swap.slot}>
            {slotLabels[swap.slot]}: {swap.before ? <Piece piece={swap.before} /> : 'Empty'} → <Piece piece={swap.after} />
        </li>)}</ul>}
        <div className='table-scroll'><table className='ledger'>
            <thead><tr><th scope='col'>Stat</th><th scope='col' className='r'>Before</th><th scope='col' className='r'>After</th><th scope='col'>Gap</th></tr></thead>
            <tbody>{option.stats.filter(row => row.minimum != null || row.stat !== GearStat.movementSpeed).map(row => {
                const gap = row.maximumAfter == null ? 0 : Math.max(0, row.maximumAfter - row.after);
                return <tr key={row.stat}>
                    <th scope='row'>{statLabels[row.stat]}</th>
                    <td className='r'>{formatStat(row.stat, row.before)}</td>
                    <td className='r'>{formatStat(row.stat, row.after)}{row.maximumAfter != null && <small className='quiet'> / {formatStat(row.stat, row.maximumAfter)} max</small>}</td>
                    <td>{row.shortBy > 0 && <div className='bad'>{formatStat(row.stat, row.shortBy)} short of goal</div>}
                        {gap > 0 && <div className='quiet'>{formatStat(row.stat, gap)} below max{gearOnly ? ' from gear' : ''}</div>}</td>
                </tr>;
            })}</tbody>
        </table></div>
        {option.requirementsToCheck.length > 0 && <><p>Check these requirements in the game. The change affects attributes.</p>
            <ul className='plain-list'>{option.requirementsToCheck.map(line => <li key={line}>{line}</li>)}</ul></>}
    </article>
);

export const MixResults = ({ mix }: { mix: GearMix }) => {
    const gearLink = `/gear?character=${encodeURIComponent(mix.character)}`;
    if (!mix.hasWornGear) return <Notice title='No gear noted' actions={<Link to={gearLink}>Go to Gear</Link>}>Note what this character wears first.</Notice>;
    const best = mix.options[0];
    const help = mix.smallestHelp;
    return (
        <Section title='What can work together' note='Fewest changes first, then the most life and energy shield added together.'>
            {mix.searchLimited && <p role='status'>The search stopped before checking everything. A better mix may still be in your notebook.</p>}
            {mix.sparePieces.length === 0 && <Notice title='No spare pieces to try' actions={<Link to='/items'>Go to the notebook</Link>}>Keep another piece, or change the level, slots or exclusions above.</Notice>}
            {best && best.missing > 0 && <p>{mix.searchLimited ? 'No mix checked reaches every minimum.' : 'No mix reaches every minimum.'} The smallest total shortfall comes first.</p>}
            {mix.options.map(option => <Mix key={option.swaps.map(swap => `${swap.slot}:${String(swap.after.id)}`).join('|')} option={option} gearOnly={mix.gearOnlyResistances} />)}
            {help && <div className='mix-help'>
                <h3>The smallest help</h3>
                <p>In the closest mix, {slotLabels[help.slot].toLowerCase()} helps with the fewest of the stats still short: {help.missingStats.map(stat => statLabels[stat].toLowerCase()).join(', ')}. <Link to={`/wanted?class=${encodeURIComponent(help.itemClass)}&character=${encodeURIComponent(mix.character)}`}>Look for {help.itemClass.toLowerCase()} in Wanted</Link>.</p>
            </div>}
            {mix.options.some(option => option.swaps.length > 0) && <p className='quiet'>Swap pieces in the game first, then open the piece in the notebook and choose Wear to note it.</p>}
        </Section>
    );
};
