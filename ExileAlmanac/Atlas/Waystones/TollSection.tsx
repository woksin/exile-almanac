import { Button } from '@cratis/components/Common';
import type { Money } from '../../Market/units';
import { useMarket } from '../../Market/useMarket';
import { Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import type { WaystoneRule } from './Listing/Listing';
import type { ModifierToll, TollOfModifiers } from './Toll/Toll';
import { certainty, deathCounts, timeWords } from './tollWords';

const average = (value: number | null | undefined, count: number, money: Money) =>
    typeof value === 'number' ? `${money.format(value)} (${count})` : 'none noted';

const perHundred = (deaths: number, runs: number) => Math.round(100 * deaths / runs);

// The same test the server uses for the words of a rule. A number range cannot be told from the pattern alone.
const ruleFor = (rules: WaystoneRule[], pattern: string) => rules.find(rule => pattern.toLowerCase().includes(rule.text.toLowerCase()));

const Row = ({ toll, rules, money, onRule }: { toll: ModifierToll; rules: WaystoneRule[]; money: Money; onRule: (pattern: string) => void }) => (
    <tr>
        <td><strong>{toll.pattern}</strong></td>
        <td>
            {deathCounts(toll)}
            {toll.enough && <p className='quiet'>{perHundred(toll.deathsWith, toll.runsWith)} deaths per 100 maps with it, {perHundred(toll.deathsWithout, toll.runsWithout)} without. {certainty(toll)}.</p>}
        </td>
        <td>{timeWords(toll)}</td>
        <td>{toll.yieldsWith + toll.yieldsWithout > 0 ? <>{average(toll.yieldWith, toll.yieldsWith, money)}<p className='quiet'>without: {average(toll.yieldWithout, toll.yieldsWithout, money)}</p></> : <span className='quiet'>none noted</span>}</td>
        <td className='r'>{ruleFor(rules, toll.pattern)
            ? <span className='quiet'>In your rules</span>
            : <Button text size='small' label='Add as a rule' aria-label={`Add ${toll.pattern} as a rule`} onClick={() => onRule(toll.pattern)} />}</td>
    </tr>
);

const Tolls = ({ tolls, rules, money, onRule }: { tolls: ModifierToll[]; rules: WaystoneRule[]; money: Money; onRule: (pattern: string) => void }) => (
    <div className='table-scroll'><table className='ledger tolls'>
        <thead><tr><th>Modifier</th><th>Deaths</th><th>Time against your usual in the same map</th><th>Average yield (maps noted)</th><th><span className='sr-only'>Rule</span></th></tr></thead>
        <tbody>{tolls.map(toll => <Row key={toll.pattern} toll={toll} rules={rules} money={money} onRule={onRule} />)}</tbody>
    </table></div>
);

/** The player's own maps with each modifier against those without it. */
export const TollSection = ({ tolls, rules, onRule }: { tolls: ReturnType<typeof TollOfModifiers.use>[0]; rules: WaystoneRule[]; onRule: (pattern: string) => void }) => {
    const { money } = useMarket();
    return (
        <Section title='What the modifiers cost you' note='Only maps whose waystone you recorded count, on both sides. Modifiers come several at a time, so a difference is no proof that this one is the cause.'>
            <QueryView result={tolls} empty={<Notice title='Nothing to compare yet'>Paste a waystone, choose I am opening this one and run the map. Its modifiers show up here when the map is over.</Notice>}>
                {all => {
                    const enough = all.filter(toll => toll.enough);
                    const few = all.filter(toll => !toll.enough);
                    return (
                        <>
                            {enough.length > 0
                                ? <><Tolls tolls={enough} rules={rules} money={money} onRule={onRule} /><p className='quiet'>Most extra deaths per map first. With many modifiers side by side, one can stand out by luck alone. Times are from finished maps without a death, unless you decided otherwise on the maps page.</p></>
                                : <p>No modifier has {all[0].runsNeeded} maps with it and {all[0].runsNeeded} without it yet, so none are ranked.</p>}
                            {few.length > 0 && <details className='few-tolls' open={enough.length === 0}><summary>{few.length} with too few maps to compare, by name</summary><Tolls tolls={few} rules={rules} money={money} onRule={onRule} /></details>}
                        </>
                    );
                }}
            </QueryView>
        </Section>
    );
};
