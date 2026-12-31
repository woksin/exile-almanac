import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { formatDate, formatDateTime, formatWhole, plural } from '../../Ui/format';
import { Page, Section } from '../../Ui/Page';
import { Notice } from '../../Ui/QueryView';
import { ClaimCharacter } from '../Characters/Claiming/Claiming';
import { MyCharacters } from '../Characters/Listing/Listing';
import { ChooseLogFile } from './Choosing/Choosing';
import { CurrentLogFollowing, type LogFollowing } from './Following/Following';
import { LogState } from './Following/LogState';
import { ForgetLogFile } from './Forgetting/Forgetting';
import { LogCheckSection } from './Reading/LogCheckSection';
import { LogFindingKind } from './Reading/LogFindingKind';
import { DeathLineSection } from './RecognisingDeaths/DeathLineSection';

const usualPlaces = [
    ['Steam', 'C:\\Program Files (x86)\\Steam\\steamapps\\common\\Path of Exile 2\\logs\\Client.txt'],
    ['Standalone', 'C:\\Program Files (x86)\\Grinding Gear Games\\Path of Exile 2\\logs\\Client.txt'],
    ['Linux, Steam', '~/.local/share/Steam/steamapps/common/Path of Exile 2/logs/Client.txt']
];

const ChooseForm = ({ suggestedPath }: { suggestedPath?: string }) => {
    const [command, setValues] = ChooseLogFile.use({ path: '' });
    const [problem, setProblem] = useState('');
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await command.execute();
        setProblem(result.isSuccess ? '' : result.validationResults[0]?.message ?? 'The path could not be saved. Try again.');
    };
    return (
        <form onSubmit={event => void submit(event)} className='bar'>
            <div className='field' style={{ flex: '1 1 28rem' }}>
                <label htmlFor='log-path'>Full path to Client.txt on this machine</label>
                <input id='log-path' className='plain' value={command.path ?? ''} spellCheck={false} aria-invalid={problem !== ''} aria-describedby='log-problem'
                    onChange={event => setValues({ path: event.target.value } as ChooseLogFile)} />
            </div>
            {suggestedPath && <Button type='button' variant='outline' label={`Use ${suggestedPath}`} onClick={() => setValues({ path: suggestedPath } as ChooseLogFile)} />}
            <Button type='submit' label='Follow this log' />
            <p id='log-problem' role='alert' className='bad' style={{ flexBasis: '100%' }}>{problem}</p>
        </form>
    );
};

const LogLocation = ({ status }: { status?: LogFollowing }) => {
    if (status?.runsInContainer) {
        return status.suggestedPath ? null : <p className='quiet'>No Client.txt at /game. Set POE2_LOGS to the game’s logs folder and run Docker Compose again, or upload the file below.</p>;
    }
    return (
        <details style={{ marginBottom: '1.25rem' }}>
            <summary>Where to find it</summary>
            <table className='ledger' style={{ width: 'auto' }}><tbody>{usualPlaces.map(([label, path]) => <tr key={label}><td className='quiet'>{label}</td><td><code>{path}</code></td></tr>)}</tbody></table>
        </details>
    );
};

// Some machines know their zone by a name the player has never seen, so the clock there says whether it is right.
const clockIn = (timeZone: string) => {
    try {
        return new Intl.DateTimeFormat('en-GB', { timeZone, hour: '2-digit', minute: '2-digit' }).format(new Date());
    } catch {
        return undefined;
    }
};

const LogTimeZone = ({ status }: { status?: LogFollowing }) => {
    if (!status?.timeZone) return null;
    const clock = clockIn(status.timeZone);
    return <>The log is read in the time zone <strong>{status.timeZone}</strong>{clock && `, where the clock says ${clock}`}.{status.runsInContainer && ' Set TZ to the time zone where you played.'}</>;
};

const ImportForm = () => {
    const [message, setMessage] = useState('');
    const [busy, setBusy] = useState(false);
    const take = async (file: File | undefined) => {
        if (!file) return;
        setBusy(true);
        setMessage(`Reading ${file.name}…`);
        try {
            const response = await fetch('/api/journal/log-file/import', { method: 'POST', body: file, headers: { 'Content-Type': 'text/plain' } });
            if (response.status === 409) {
                setMessage(await response.text());
                return;
            }
            if (!response.ok) throw new Error();
            const { sessions, names } = await response.json() as { sessions: number; names: unknown[] };
            setMessage(sessions === 0 ? 'No play was recognized in that file. Check that it is Path of Exile 2’s Client.txt.' : `Read ${plural(sessions, 'session')} and ${plural(names.length, 'character name')}.`);
        } catch {
            setMessage('The file could not be read. Check that it is under 1 GB and try again.');
        } finally {
            setBusy(false);
        }
    };
    return (
        <div className='field'>
            <label htmlFor='log-upload'>Or read a copy once</label>
            <input id='log-upload' type='file' accept='.txt,text/plain' disabled={busy} onChange={event => void take(event.target.files?.[0])} />
            <p role='status' className='quiet'>{message}</p>
        </div>
    );
};

const ClaimButton = ({ name }: { name: string }) => {
    const [command] = ClaimCharacter.use({ name });
    const [busy, setBusy] = useState(false);
    const claim = async () => {
        setBusy(true);
        await command.execute();
        setBusy(false);
    };
    return <Button size='small' variant='outline' label='This is mine' loading={busy} aria-label={`${name} is mine`} onClick={() => void claim()} />;
};

export const LogPage = () => {
    const [following] = CurrentLogFollowing.use();
    const [characters] = MyCharacters.use();
    const [forget] = ForgetLogFile.use();
    const status = following.data;
    // English death lines need no teaching, so the question would only be in the way there.
    const otherLanguage = [status?.followedCheck, status?.importedCheck].some(check =>
        check?.findings.some(finding => finding.kind === LogFindingKind.nonEnglishLevels || finding.kind === LogFindingKind.possibleNonEnglish));
    const mine = new Set((characters.data ?? []).map(character => character.id));
    const followed = status?.state !== undefined && status.state !== LogState.notChosen;
    return (
        <Page title='Game log' lead='Path of Exile 2 writes a log while you play. The almanac reads that file and nothing else: it never touches the game, and nothing in it leaves this machine.'>
            <Section title='The file' note={status && <LogTimeZone status={status} />}>
                {status?.state === LogState.following && (
                    <Notice title='Following your log' actions={<Button size='small' variant='outline' tone='neutral' label='Stop following' onClick={() => void forget.execute()} />}>
                        <span style={{ overflowWrap: 'anywhere' }}>{status.path}</span>{status.readAt && `. Last checked ${formatDateTime(status.readAt)}.`}
                    </Notice>
                )}
                {status?.state === LogState.missing && <Notice failed title='The log is not there any more'>Nothing exists at {status.path}. Following resumes by itself if it comes back, or enter a new path below.</Notice>}
                {status?.state === LogState.unreadable && <Notice failed title='The log cannot be read'>The almanac is not allowed to open {status.path}. It keeps trying.</Notice>}
                {status?.state !== LogState.following && (
                    <div style={{ marginTop: followed ? '1.25rem' : 0 }}>
                        <ChooseForm suggestedPath={status?.suggestedPath} />
                        <LogLocation status={status} />
                    </div>
                )}
                <div style={{ marginTop: '1.25rem' }}><ImportForm /></div>
            </Section>
            <LogCheckSection followed={status?.followedCheck} imported={status?.importedCheck} loading={following.isPerforming} failed={following.hasExceptions || !following.isAuthorized} />
            <Section title='Which characters are yours?' note='Levels, deaths and rewards are only recorded for characters you pick.'>
                {!status?.names?.length ? <p className='quiet'>Names appear here once a log has been read.</p> : (
                    <div className='table-scroll'>
                        <table className='ledger'>
                            <thead><tr><th>Name</th><th>Class</th><th className='r'>Level</th><th className='r'>Mentions</th><th>Last mentioned</th><th><span className='sr'>Yours</span></th></tr></thead>
                            <tbody>
                                {status.names.map(name => (
                                    <tr key={name.name}>
                                        <td>{name.name}</td><td>{name.class}</td><td className='r'>{name.level || ''}</td><td className='r'>{formatWhole(name.mentions)}</td>
                                        <td className='quiet'>{formatDate(name.lastSeenAt)}</td>
                                        <td className='r'>{mine.has(name.name) ? <span className='good'>Yours</span> : <ClaimButton name={name.name} />}</td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                )}
            </Section>
            {!following.isPerforming && status && (status.deathWording || otherLanguage) && <DeathLineSection wording={status.deathWording} candidates={status.deathCandidates ?? []} />}
        </Page>
    );
};
