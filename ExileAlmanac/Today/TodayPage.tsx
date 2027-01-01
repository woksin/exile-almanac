import { MarksSection } from '../Journal/Markers/MarksSection';
import { Link } from 'react-router-dom';
import { DeadlyAreas } from '../Journal/Deaths/Listing/Listing';
import { NothingRecorded } from '../Journal/LogFile/NothingRecorded';
import { CurrentPlanSection } from '../Journal/Plans/CurrentPlanSection';
import { AllSessions } from '../Journal/Sessions/Listing/Listing';
import { DayChart } from '../Journal/Sessions/Ribbons/DayChart';
import { RecentRibbons } from '../Journal/Sessions/Ribbons/Ribbons';
import { LookBackLine } from '../Recap/LookingBack/LookBackLine';
import { OnThisDaySection } from '../Recap/Story/OnThisDay/OnThisDaySection';
import { formatDuration, formatWhole } from '../Ui/format';
import { Figure, Figures, Page, Section } from '../Ui/Page';
import { QueryView } from '../Ui/QueryView';
import { SavingLine } from '../Vault/Savings/SavingLine';
import { PatchNotesSection } from './PatchNotes/PatchNotesSection';
import { SinceLastHereSection } from './SinceLastHere/SinceLastHereSection';

const week = 7 * 86400000;

export const TodayPage = () => {
    const [sessions] = AllSessions.use();
    const [ribbons] = RecentRibbons.use({ sessions: 60 });
    const [deadly] = DeadlyAreas.use();
    return (
        <Page title='Today'>
            <SinceLastHereSection />
            <PatchNotesSection />
            <QueryView result={sessions} empty={<NothingRecorded />}>
                {rows => {
                    // Measured from the last day played, so coming back after a break still shows something useful.
                    const latest = Math.max(...rows.map(row => new Date(row.endedAt).getTime()));
                    const recent = rows.filter(row => new Date(row.startedAt).getTime() > latest - week);
                    const played = recent.reduce((sum, row) => sum + (new Date(row.endedAt).getTime() - new Date(row.startedAt).getTime()) / 1000, 0);
                    const total = (pick: (row: typeof rows[number]) => number) => recent.reduce((sum, row) => sum + pick(row), 0);
                    return (
                        <>
                            <CurrentPlanSection />
                            <Section title={Date.now() - latest < week ? 'This past week' : 'Your last week of play'}>
                                <Figures>
                                    <Figure label='Played' value={formatDuration(played)} />
                                    <Figure label='In town or hideout' value={`${Math.round(100 * total(row => row.townSeconds) / Math.max(1, played))}%`} />
                                    <Figure label='Areas' value={formatWhole(total(row => row.areas))} />
                                    <Figure label='Maps' value={formatWhole(total(row => row.maps))} />
                                    <Figure label='Levels gained' value={formatWhole(total(row => row.levelsGained))} />
                                    <Figure label='Deaths' value={formatWhole(total(row => row.deaths))} />
                                </Figures>
                            </Section>
                            <Section title='When you played' note={<Link to='/sessions'>All sessions</Link>}>
                                <QueryView result={ribbons} empty={null}>{data => <DayChart ribbons={data} days={14} />}</QueryView>
                                <LookBackLine />
                                <MarksSection />
                            </Section>
                            <SavingLine />
                            <OnThisDaySection />
                            {deadly.data?.length > 0 && (
                                <Section title='Watch out for' note={<Link to='/deaths'>All deaths</Link>}>
                                    <p>{deadly.data.slice(0, 3).map(area => `${area.areaName} (${area.deaths.length})`).join(', ')} {deadly.data.length === 1 ? 'has' : 'have'} killed you the most.</p>
                                </Section>
                            )}
                        </>
                    );
                }}
            </QueryView>
        </Page>
    );
};
