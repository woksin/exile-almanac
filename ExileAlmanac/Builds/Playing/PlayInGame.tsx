import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { plural } from '../../Ui/format';
import { QueryView } from '../../Ui/QueryView';
import { type BuildFile, PlannerHistoryFile, PlannerVersionFile } from './Playing';

const Details = ({ file, whole }: { file: BuildFile; whole: boolean }) => {
    const notes = file.notes;
    const omitted = [
        notes.passivesLeftOut > 0 && plural(notes.passivesLeftOut, 'unknown or unsupported passive'),
        notes.otherAscendancyPassives > 0 && `${plural(notes.otherAscendancyPassives, 'passive')} from another ascendancy`,
        notes.metaGems > 0 && plural(notes.metaGems, 'meta gem'),
        notes.unknownGems > 0 && plural(notes.unknownGems, 'unknown gem'),
        notes.unlinkedGems > 0 && `${plural(notes.unlinkedGems, 'gem')} without a supported link`,
        notes.gearLeftOut > 0 && `${plural(notes.gearLeftOut, 'gear hint')} for unread items or unlisted slots`,
        notes.earlierStretches > 0 && `${plural(notes.earlierStretches, 'earlier level range')} for things used again`,
        notes.unknownAscendancy && '1 unknown ascendancy'
    ].filter(Boolean);
    const download = () => {
        const url = URL.createObjectURL(new Blob([file.json], { type: 'application/json' }));
        Object.assign(document.createElement('a'), { href: url, download: file.fileName }).click();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    };
    return (
        <div style={{ margin: '0.8rem 0', overflowWrap: 'anywhere' }}>
            <Button size='small' label='Download .build file' onClick={download} />
            {omitted.length > 0 && <p>Left out: {omitted.join(', ')}{whole && ' (counted across saved versions)'}.</p>}
            {notes.untimedEntries > 0 && <p>{plural(notes.untimedEntries, 'entry has', 'entries have')} no level range because the log does not give usable levels for both ends.</p>}
            {whole && <p>Ranges come from the game log. Versions started at the same level can overlap. If something was dropped and used again, the file keeps its latest stretch. It uses the latest ascendancy.</p>}
            <p>Gear is shown as hints. Gem levels, quality and on/off switches are not carried over. The game does not support meta gems.</p>
            <p>Copy the file into the Build Planner folder yourself. The format is experimental.</p>
            <p>Windows: <code>C:/Users/Name/Documents/My Games/Path of Exile 2/BuildPlanner</code></p>
            <p>SteamOS: <code>/home/deck/.local/share/Steam/steamapps/compatdata/2315204395/pfx/drive_c/users/steamuser/Documents/My Games/Path of Exile 2/BuildPlanner</code></p>
        </div>
    );
};

const Version = ({ version }: { version: Guid }) => {
    const [result] = PlannerVersionFile.use({ version });
    return <QueryView result={result} empty={<p className='quiet'>This version was removed.</p>}>{([file]) => <Details file={file} whole={false} />}</QueryView>;
};

const History = ({ character }: { character: string }) => {
    const [result] = PlannerHistoryFile.use({ character });
    return <QueryView result={result} empty={<p className='quiet'>Save a version first.</p>}>{([file]) => <Details file={file} whole />}</QueryView>;
};

export const PlayInGame = (props: { version: Guid } | { character: string }) => {
    const [open, setOpen] = useState(false);
    return (
        <details style={{ marginTop: '0.8rem' }} onToggle={event => { if (event.target === event.currentTarget) setOpen(event.currentTarget.open); }}>
            <summary>{'version' in props ? 'Play this version in the game' : 'Play the whole build history in the game'}</summary>
            {open && ('version' in props ? <Version version={props.version} /> : <History character={props.character} />)}
        </details>
    );
};
