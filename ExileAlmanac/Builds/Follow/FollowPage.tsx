import { useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { type CharacterSummary, MyCharacters } from '../../Journal/Characters/Listing/Listing';
import { failure } from '../../Ui/failure';
import { plural } from '../../Ui/format';
import { Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { ChooseStage } from './Choosing/Choosing';
import { Equipment } from './Equipment';
import { Gems } from './Gems';
import { GuideForm } from './GuideForm';
import { LeaveBuild } from './Leaving/Leaving';
import { Passives } from './Passives';
import { type FollowProgress, ProgressOf } from './Progress/Progress';

const Followed = ({ progress, characters }: { progress: FollowProgress; characters: string[] }) => {
    const { build, character, shownStage, chosenStage, stages } = progress;
    const [pick] = ChooseStage.use();
    const [leave] = LeaveBuild.use();
    const [confirm] = useConfirmationDialog('Stop following this build?', 'Your saved versions and wishes will not change.', DialogButtons.YesNo);
    const [form, showForm] = useState<'renew' | 'replace'>();
    const [message, setMessage] = useState('');
    const [busy, setBusy] = useState(false);
    const stage = stages[shownStage];
    const choiceMissing = build.chosen && chosenStage == null;
    const choose = async (value: string) => {
        if (value === 'missing') return;
        setBusy(true);
        try { setMessage(failure(await Object.assign(pick, { character, revision: build.revision, stage: value === 'auto' ? undefined : Number(value) }).execute())); }
        finally { setBusy(false); }
    };
    const stop = async () => {
        if (await confirm() !== DialogResult.Yes) return;
        setBusy(true);
        try { setMessage(failure(await Object.assign(leave, { character, revision: build.revision }).execute())); }
        finally { setBusy(false); }
    };
    const guide = build.guide;
    return <>
        <Section title={build.name} note={[guide.class, guide.ascendancy, `guide level ${guide.level}`].filter(Boolean).join(', ')}>
            {build.note && <p style={{ overflowWrap: 'anywhere' }}>{build.note}</p>}
            <p>{progress.level > 0 && `Level ${progress.level}. `}<strong>Stage:</strong> {stage.title}, {plural(stage.passives, 'passive')}.{progress.tree && ` ${character} has ${progress.tree.passives}.`}</p>
            {!!stage.unknown && <p className='quiet'>{plural(stage.unknown, 'guide passive')} not known to the bundled tree.</p>}
            {!!guide.omittedStages && <p className='quiet'>{plural(guide.omittedStages, 'more stage', 'more stages')} not shown. Only the first {guide.stages.length} were kept.</p>}
            {progress.class && progress.class !== guide.class && <p>The guide is for {guide.class}. {character} is {progress.class}.</p>}
            {progress.ascendancy && guide.ascendancy && progress.ascendancy !== guide.ascendancy && <p>The guide uses {guide.ascendancy}. {character} is {progress.ascendancy}.</p>}
            {choiceMissing && <p>The newer code no longer lists your chosen stage, {build.chosen?.title}. Showing the first stage until you choose again.</p>}
            {!build.chosen && progress.workedOutStage == null && <p className='quiet'>Showing the first stage. No stage was worked out.</p>}
            <div className='bar'>
                <div className='field'><label htmlFor='guide-stage'>Choose a stage</label>
                    <select id='guide-stage' className='plain' style={{ maxWidth: '100%' }} disabled={busy} value={chosenStage ?? (choiceMissing ? 'missing' : 'auto')} onChange={event => void choose(event.target.value)}>
                        <option value='auto'>Work it out for me</option>
                        {choiceMissing && <option value='missing' disabled>Chosen stage not in this code</option>}
                        {stages.map((entry, index) => <option key={index} value={index}>{entry.title} ({plural(entry.passives, 'passive')})</option>)}
                    </select>
                </div>
                <Button size='small' text label='Paste a newer code' onClick={() => showForm(form === 'renew' ? undefined : 'renew')} />
                <Button size='small' text label='Follow another build' onClick={() => showForm(form === 'replace' ? undefined : 'replace')} />
                <Button size='small' text label='Stop following' disabled={busy} onClick={() => void stop()} />
            </div>
            {message && <p role='alert' className='bad'>{message}</p>}
            {form && <GuideForm key={form} character={character} current={build} renew={form === 'renew'} done={() => showForm(undefined)} />}
        </Section>
        <Passives key={`tree:${shownStage}`} progress={progress} />
        <Gems key={`gems:${shownStage}`} progress={progress} />
        <Equipment key={`items:${shownStage}`} progress={progress} characters={characters} />
    </>;
};

const CharacterGuide = ({ character, all }: { character: CharacterSummary; all: CharacterSummary[] }) => {
    const [query] = ProgressOf.use({ character: character.id });
    return <QueryView result={query} empty={<Section title='Follow a guide'><GuideForm character={character.id} done={() => undefined} /></Section>}>
        {rows => {
            const progress = rows.find(row => row.character === character.id);
            return progress ? <Followed key={String(progress.build.revision)} progress={progress} characters={all.map(row => row.id)} /> : <p role='status'>Loading this character’s guide…</p>;
        }}
    </QueryView>;
};

export const FollowPage = () => {
    const [characters] = MyCharacters.use();
    const [search, setSearch] = useSearchParams();
    return <Page title='Follow a build' lead='Keep a Path of Building guide beside your own character, and see what is next.'>
        <QueryView result={characters} empty={<Notice title='No character is yours yet' actions={<Link to='/log'>Open the game log page</Link>}>Mark a character as yours before following a build.</Notice>}>
            {all => {
                const character = all.find(candidate => candidate.id === search.get('character')) ?? all[0];
                return <>
                    <div className='bar'><div className='field'><label htmlFor='follow-character'>Character</label>
                        <select id='follow-character' className='plain' value={character.id} onChange={event => setSearch({ character: event.target.value }, { replace: true })}>
                            {all.map(candidate => <option key={candidate.id}>{candidate.id}</option>)}
                        </select>
                    </div></div>
                    <CharacterGuide key={character.id} character={character} all={all} />
                </>;
            }}
        </QueryView>
    </Page>;
};
