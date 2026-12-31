import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { formatAmount, formatDate, formatDuration, formatWhole } from '../../Ui/format';
import { Figure, Figures, Section } from '../../Ui/Page';
import { formatClock } from '../Bests/times';
import type { BossFight } from './Fights/Fights';
import { TryMarks } from './TryMarks';
import { TryRow } from './TryRow';

const step = 10;

const count = (value: number, one: string, many: string) => `${formatWhole(value)} ${value === 1 ? one : many}`;

const winning = (fight: BossFight) => {
    if (typeof fight.triesToFirstWin !== 'number') return 'No win marked yet. If you have beaten this boss, mark the try below.';
    const first = `First win on try ${formatWhole(fight.triesToFirstWin)}, after ${formatDuration(fight.secondsToFirstWin ?? 0)} inside in all.`;
    const since = fight.triesSinceFirstWin ?? 0;
    return since === 0 ? first : `${first} Since then: ${count(fight.wins - 1, 'win', 'wins')} in ${count(since, 'try', 'tries')}.`;
};

const comparison = (fight: BossFight) =>
    `Your first three tries were usually ${formatClock(fight.firstTriesSeconds ?? 0)} long, with ${count(fight.firstTriesDeaths ?? 0, 'death', 'deaths')} in all. `
    + `Your last three: ${formatClock(fight.lastTriesSeconds ?? 0)}, with ${count(fight.lastTriesDeaths ?? 0, 'death', 'deaths')}. Longer can mean you lived longer, or that the fight took longer.`;

/** The player's tries at one boss, compared only with each other. */
export const BossSection = ({ fight }: { fight: BossFight }) => {
    const [shown, setShown] = useState(step);
    const tries = [...fight.tries];
    const newest = [...tries].reverse();
    const guesses = tries.filter(attempt => attempt.mayBeWin).length;
    const clock = (seconds?: number) => typeof seconds === 'number' ? formatClock(seconds) : 'not yet';
    const from = formatDate(fight.firstAt);
    const to = formatDate(fight.lastAt);
    return (
        <Section title={fight.areaName} note={from === to ? from : `${from} to ${to}`}>
            <Figures>
                <Figure label='Tries' value={formatWhole(tries.length)} />
                <Figure label='Wins you marked' value={formatWhole(fight.wins)} />
                <Figure label='Time inside' value={formatDuration(fight.seconds)} />
                <Figure label='Usual try' value={clock(fight.usualSeconds)} />
                <Figure label='Longest' value={clock(fight.longestSeconds)} />
                <Figure label='Latest' value={clock(fight.latestSeconds)} />
                <Figure label='Deaths per try' value={formatAmount(fight.deaths / tries.length)} />
            </Figures>
            <TryMarks name={fight.areaName} tries={tries} />
            <div style={{ maxWidth: '75ch', marginBottom: '1.2rem' }}>
                <p>{winning(fight)}</p>
                {typeof fight.firstTriesSeconds === 'number'
                    ? <p>{comparison(fight)}</p>
                    : <p className='quiet'>With six finished tries, the last three are compared with the first three.</p>}
                {guesses > 0 && <p className='quiet'>A long try without a death may be a win. {count(guesses, 'try fits', 'tries fit')} that; only you know.</p>}
                {!fight.pinnacle && <p className='quiet'>The game names this area after its boss, but there may be more than the boss inside, so the time may hold more than the fight.</p>}
            </div>
            <div className='table-scroll'><table className='ledger'>
                <thead><tr><th>Try</th><th>Started</th><th className='r'>Inside</th><th className='r'>Entries</th><th className='r'>Deaths</th><th>Character</th><th className='r'>Area level</th><th>Outcome</th><th><span className='sr-only'>Change</span></th></tr></thead>
                <tbody>{newest.slice(0, shown).map((attempt, index) => <TryRow key={attempt.id} attempt={attempt} number={tries.length - index} name={fight.areaName} />)}</tbody>
            </table></div>
            {newest.length > shown && <p style={{ marginTop: '0.8rem' }}><Button outlined label={`Show ${Math.min(step, newest.length - shown)} more`} aria-label={`Show more tries in ${fight.areaName}`} onClick={() => setShown(shown + step)} /></p>}
        </Section>
    );
};
