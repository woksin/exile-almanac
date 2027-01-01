import { useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { type CharacterSummary, MyCharacters } from '../Journal/Characters/Listing/Listing';
import { failure } from '../Ui/failure';
import { formatDateTime } from '../Ui/format';
import { Page, Section } from '../Ui/Page';
import { Notice, QueryView } from '../Ui/QueryView';
import { Changes } from './Changes';
import { type BuildStep, StepsOfCharacter } from './Comparing/Comparing';
import { DiscardBuild } from './Discarding/Discarding';
import { TreeSection } from './Growing/TreeSection';
import { PlayAround } from './PlayAround';
import { PlayInGame } from './Playing/PlayInGame';
import { SaveForm } from './SaveForm';
import { VersionTimeline } from './VersionTimeline';
import { LoggedTreeSection } from './TreeFromLog/LoggedTreeSection';
import { WholeBuild } from './WholeBuild';

const Version = ({ step, number }: { step: BuildStep; number: number }) => {
    const [open, setOpen] = useState(false);
    const [message, setMessage] = useState('');
    const [discard] = DiscardBuild.use();
    const [confirm] = useConfirmationDialog('Remove this version?', `Version ${number} is taken off the timeline, and the versions around it are compared with each other instead.`, DialogButtons.YesNo);
    const remove = async () => {
        if (await confirm() !== DialogResult.Yes) return;
        setMessage(failure(await Object.assign(discard, { buildVersionId: step.id }).execute()));
    };
    return (
        <Section title={`Version ${number}`} note={`${step.usedUntil ? `${formatDateTime(step.usedFrom)} to ${formatDateTime(step.usedUntil)}` : `Since ${formatDateTime(step.usedFrom)}`}`}>
            <p>{[step.ascendancy ? `${step.class}, ${step.ascendancy}` : step.class, `level ${step.level}`, step.mainSkill].filter(Boolean).join(', ')}</p>
            {step.note && <p style={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{step.note}</p>}
            <div className='columns'>
                <div style={{ overflowWrap: 'anywhere', minWidth: 0 }}>{step.changes ? <Changes step={step} changes={step.changes} /> : <p className='quiet'>The first version. Save another after you change the build, and the differences are listed there.</p>}</div>
                <div style={{ minWidth: 0 }}><PlayAround before={step.before} after={step.after} first={!step.changes} latest={!step.usedUntil} /></div>
            </div>
            <details style={{ marginTop: '0.8rem' }} onToggle={event => { if (event.target === event.currentTarget) setOpen(event.currentTarget.open); }}>
                <summary>The whole build and its code</summary>
                {open && <WholeBuild version={String(step.id)} />}
            </details>
            <PlayInGame version={step.id} />
            <p style={{ marginTop: '0.8rem' }}><Button size='small' text label='Remove' aria-label={`Remove version ${number}`} onClick={() => void remove()} /></p>
            {message && <p role='alert' className='bad'>{message}</p>}
        </Section>
    );
};

const History = ({ character }: { character: CharacterSummary }) => {
    const [steps] = StepsOfCharacter.use({ character: character.id });
    return (
        <>
            <p><Link to={`/follow?character=${encodeURIComponent(character.id)}`}>Follow a build guide for {character.id}</Link></p>
            <Section title='Save a version'><SaveForm character={character.id} /></Section>
            <QueryView result={steps} empty={<div style={{ marginTop: '1.75rem' }}><Notice title={`No versions of ${character.id} yet`}>Paste a code above. Save a new one each time you change the build, and the almanac shows what differs and how you played on either side.</Notice><TreeSection character={character.id} /><LoggedTreeSection character={character.id} /></div>}>
                {all => (
                    <>
                        <Section title='Level and versions' note='Each numbered line is where a version began.'><VersionTimeline steps={all} curve={character.curve} until={character.lastSeenAt} /><PlayInGame character={character.id} /></Section>
                        <TreeSection character={character.id} />
                        <LoggedTreeSection character={character.id} />
                        {all.map((step, index) => <Version key={String(step.id)} step={step} number={all.length - index} />)}
                    </>
                )}
            </QueryView>
        </>
    );
};

export const BuildsPage = () => {
    const [characters] = MyCharacters.use();
    const [search, setSearch] = useSearchParams();
    return (
        <Page title='Builds' lead='Keep a version of your build each time you change it, and see later what you changed and how you played on either side.'>
            <QueryView result={characters} empty={<Notice title='No character is yours yet' actions={<Link to='/log'>Open the game log page</Link>}>A build belongs to a character. Say which names in the log are yours, then come back with a code from Path of Building.</Notice>}>
                {all => {
                    const character = all.find(candidate => candidate.id === search.get('character')) ?? all[0];
                    return (
                        <>
                            <div className='bar'><div className='field'><label htmlFor='build-character'>Character</label>
                                <select id='build-character' className='plain' value={character.id} onChange={event => setSearch({ character: event.target.value }, { replace: true })}>{all.map(candidate => <option key={candidate.id}>{candidate.id}</option>)}</select>
                            </div></div>
                            <History key={character.id} character={character} />
                        </>
                    );
                }}
            </QueryView>
        </Page>
    );
};
