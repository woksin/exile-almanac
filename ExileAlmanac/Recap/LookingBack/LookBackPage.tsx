import { MarksBetween } from './MarksBetween';
import { useState } from 'react';
import { NothingRecorded } from '../../Journal/LogFile/NothingRecorded';
import { formatDate, plural } from '../../Ui/format';
import { Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { daySeconds, keepLeagueStart, readLeagueStart } from '../leagueStart';
import { AllNumbers } from './AllNumbers';
import { type LookBack, RecentAgainstUsual } from './Comparing/Comparing';
import { Difference } from './Comparing/Difference';
import { StandingOut } from './StandingOut';
import { Thoughts } from './Thoughts';
import { Tries } from './Tries';

const Verdict = ({ look }: { look: LookBack }) => {
    const chosen = look.measures.find(one => one.measure === look.standsOut);
    if (chosen) return <StandingOut look={look} measured={chosen} />;
    const known = look.measures.filter(one => one.difference !== Difference.unknown).length;
    const missing = look.daysNeeded - look.recentDays - look.earlierDays;
    return (
        <Section title={known > 0 ? 'Nothing stands out' : 'Too little to compare yet'}>
            <p style={{ maxWidth: '65ch' }}>{missing > 0
                ? `It takes ${look.daysNeeded} days with play to know what is usual for you, and there are ${look.recentDays + look.earlierDays} so far. ${plural(missing, 'day')} to go.`
                : known === 0
                ? 'Keep playing, or choose a later day for recent play so that more counts as earlier. The table below says what each number needs.'
                : known === look.measures.length
                    ? 'Your recent play is within your own usual range.'
                    : `What can be compared, ${known} of ${look.measures.length} numbers, is within your own usual range. The rest has too little data.`}</p>
        </Section>
    );
};

const Compared = ({ look, leagueChosen }: { look: LookBack; leagueChosen: boolean }) => (
    <>
        <p className='quiet' style={{ maxWidth: '70ch', marginBottom: '1.25rem' }}>
            Recent: {plural(look.recentDays, 'day')} with play since {formatDate(look.recentFrom)}. {look.earlierFrom
                ? `Earlier: ${plural(look.earlierDays, 'day')} with play since ${formatDate(look.earlierFrom)}.`
                : 'There is no earlier play to compare with.'}
            {leagueChosen && !look.onlyThisLeague && look.earlierFrom && ' There is too little earlier play in this league, so all earlier play is used.'}
        </p>
        <Verdict look={look} />
        <Tries />
        <Thoughts measures={look.measures} />
        <AllNumbers measures={look.measures} />
    </>
);

export const LookBackPage = () => {
    const [recent, setRecent] = useState('');
    const [league, setLeague] = useState(readLeagueStart);
    const [looked] = RecentAgainstUsual.use({ recentSince: daySeconds(recent), leagueStart: daySeconds(league) });
    return (
        <Page title='Look back' lead='Your recent play beside your own earlier play. At most one thing is named, and only when it is outside your usual range.'>
            <div className='bar'>
                <div className='field'>
                    <label htmlFor='look-back-recent'>Recent play since</label>
                    <input id='look-back-recent' className='plain' type='date' value={recent} onChange={event => setRecent(event.target.value)} aria-describedby='look-back-help' />
                </div>
                <div className='field'>
                    <label htmlFor='look-back-league'>Your league began</label>
                    <input id='look-back-league' className='plain' type='date' value={league} onChange={event => { keepLeagueStart(event.target.value); setLeague(event.target.value); }} aria-describedby='look-back-help' />
                </div>
            </div>
            <p id='look-back-help' className='quiet' style={{ maxWidth: '70ch' }}>Without a date, recent is your last 14 days with play, or down to 6 while your history is short. The game log does not say when a league began; empty uses all earlier play.</p>
            <QueryView result={looked} empty={recent || league
                ? <Notice title='Nothing was played since that day'>Choose an earlier day, or empty the fields.</Notice>
                : <NothingRecorded />}>
                {([look]) => <><MarksBetween from={look.earlierFrom} /><Compared look={look} leagueChosen={league !== ''} /></>}
            </QueryView>
        </Page>
    );
};
