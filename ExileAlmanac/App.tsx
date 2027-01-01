import { lazy, Suspense } from 'react';
import { BrowserRouter, Route, Routes } from 'react-router-dom';
import { DialogComponents } from '@cratis/arc.react/dialogs';
import { BusyIndicatorDialog, ConfirmationDialog } from '@cratis/components/Dialogs';
import { AskPage } from './Ask/AskPage';
import { AtlasPage } from './Atlas/AtlasPage';
import { BossesPage } from './Atlas/Bosses/BossesPage';
import { DropsPage } from './Atlas/Drops/DropsPage';
import { WaystonesPage } from './Atlas/Waystones/WaystonesPage';
import { BuildsPage } from './Builds/BuildsPage';
import { FollowPage } from './Builds/Follow/FollowPage';
import { CampaignPage } from './Campaign/CampaignPage';
import { RewardsPage } from './Campaign/Rewards/Checking/RewardsPage';
import { LevellingPage } from './Campaign/Levelling/LevellingPage';
import { ItemPasteProvider } from './Finding/ItemPaste/ItemPasteProvider';
import { GearPage } from './Gear/GearPage';
import { MixPage } from './Gear/Mixing/MixPage';
import { NotebookPage } from './Gear/NotebookPage';
import { WantedPage } from './Gear/Wanted/WantedPage';
import { CharacterPage } from './Journal/Characters/CharacterPage';
import { CharactersPage } from './Journal/Characters/CharactersPage';
import { DeathsPage } from './Journal/Deaths/DeathsPage';
import { LogPage } from './Journal/LogFile/LogPage';
import { PlanPage } from './Journal/Plans/PlanPage';
import { SessionPage } from './Journal/Sessions/SessionPage';
import { SessionsPage } from './Journal/Sessions/SessionsPage';
import { KeepingPage } from './Keeping/KeepingPage';
import { AllPagesPage } from './Layout/AllPagesPage';
import { AppShell } from './Layout/AppShell';
import { NotFoundPage } from './Layout/NotFoundPage';
import { ExchangeItemPage } from './Market/Exchange/ExchangeItemPage';
import { ExchangePage } from './Market/Exchange/ExchangePage';
import { GuessPage } from './Market/Guessing/GuessPage';
import { PricePage } from './Market/PricePage';
import { PricesPage } from './Market/PricesPage';
import { NowPage } from './NowPlaying/NowPage';
import { CapsulesPage } from './Recap/Capsules/CapsulesPage';
import { RecapPage } from './Recap/RecapPage';
import { LookBackPage } from './Recap/LookingBack/LookBackPage';
import { StoryPage } from './Recap/Story/StoryPage';
import { ThenAndNowPage } from './Recap/ThenAndNow/ThenAndNowPage';
import { TodayPage } from './Today/TodayPage';
import { HindsightPage } from './Vault/Hindsight/HindsightPage';
import { HoursPage } from './Vault/Hours/Reading/HoursPage';
import { rememberVisits } from './Today/SinceLastHere/lastHere';
import { SalesPage } from './Vault/Sales/SalesPage';
import { SavingsPage } from './Vault/Savings/SavingsPage';
import { WorthPage } from './Vault/Worth/WorthPage';
import { ChancesPage } from './Workbench/Chances/ChancesPage';
import { CraftsPage } from './Workbench/Crafts/CraftsPage';
import { FilterPage } from './Workbench/Filter/FilterPage';
import { ModifiersPage } from './Workbench/Modifiers';
import { SearchesPage } from './Workbench/Searches/SearchesPage';

// The explorer brings its own drawing engine, so it loads only when it is opened.
const ExplorerPage = lazy(async () => ({ default: (await import('./Explorer/ExplorerPage')).ExplorerPage }));

rememberVisits();

const App = () => (
    <DialogComponents confirmation={ConfirmationDialog} busyIndicator={BusyIndicatorDialog}>
        <BrowserRouter basename={import.meta.env.BASE_URL}>
            <ItemPasteProvider>
                <Routes>
                    <Route path='/now' element={<NowPage />} />
                    <Route element={<AppShell />}>
                        <Route path='/' element={<TodayPage />} />
                        <Route path='/plan' element={<PlanPage />} />
                        <Route path='/sessions' element={<SessionsPage />} />
                        <Route path='/sessions/:id' element={<SessionPage />} />
                        <Route path='/characters' element={<CharactersPage />} />
                        <Route path='/characters/:name' element={<CharacterPage />} />
                        <Route path='/deaths' element={<DeathsPage />} />
                        <Route path='/prices' element={<PricesPage />} />
                        <Route path='/prices/:itemId' element={<PricePage />} />
                        <Route path='/exchange' element={<ExchangePage />} />
                        <Route path='/exchange/:itemId' element={<ExchangeItemPage />} />
                        <Route path='/guess' element={<GuessPage />} />
                        <Route path='/worth' element={<WorthPage />} />
                        <Route path='/hours' element={<HoursPage />} />
                        <Route path='/sales' element={<SalesPage />} />
                        <Route path='/goals' element={<SavingsPage />} />
                        <Route path='/maps' element={<AtlasPage />} />
                        <Route path='/bosses' element={<BossesPage />} />
                        <Route path='/drops' element={<DropsPage />} />
                        <Route path='/waystones' element={<WaystonesPage />} />
                        <Route path='/campaign' element={<CampaignPage />} />
                        <Route path='/rewards' element={<RewardsPage />} />
                        <Route path='/levelling' element={<LevellingPage />} />
                        <Route path='/items' element={<NotebookPage />} />
                        <Route path='/gear' element={<GearPage />} />
                        <Route path='/gear/mix' element={<MixPage />} />
                        <Route path='/wanted' element={<WantedPage />} />
                        <Route path='/builds' element={<BuildsPage />} />
                        <Route path='/follow' element={<FollowPage />} />
                        <Route path='/crafts' element={<CraftsPage />} />
                        <Route path='/modifiers' element={<ModifiersPage />} />
                        <Route path='/chances' element={<ChancesPage />} />
                        <Route path='/searches' element={<SearchesPage />} />
                        <Route path='/filter' element={<FilterPage />} />
                        <Route path='/weeks' element={<RecapPage />} />
                        <Route path='/hindsight' element={<HindsightPage />} />
                        <Route path='/ask' element={<AskPage />} />
                        <Route path='/explorer' element={<Suspense fallback={<main className='page'><p className='quiet' role='status'>Loading…</p></main>}><ExplorerPage /></Suspense>} />
                        <Route path='/look-back' element={<LookBackPage />} />
                        <Route path='/league' element={<StoryPage />} />
                        <Route path='/then-and-now' element={<ThenAndNowPage />} />
                        <Route path='/capsules' element={<CapsulesPage />} />
                        <Route path='/keeping' element={<KeepingPage />} />
                        <Route path='/pages' element={<AllPagesPage />} />
                        <Route path='/log' element={<LogPage />} />
                        <Route path='*' element={<NotFoundPage />} />
                    </Route>
                </Routes>
            </ItemPasteProvider>
        </BrowserRouter>
    </DialogComponents>
);

export default App;
