import { useState } from 'react';
import { Link } from 'react-router-dom';
import { TreeCanvas } from '../Growing/TreeCanvas';
import { Kind, type TreeNode } from '../Growing/tree';
import { Section } from '../../Ui/Page';
import { formatDateTime, plural } from '../../Ui/format';
import type { FollowProgress } from './Progress/Progress';
import { useGuideTree } from './useGuideTree';

const noMatches = new Set<TreeNode>();
const PassiveNames = ({ nodes }: { nodes: TreeNode[] }) => nodes.length ?
    <span>{nodes.slice(0, 8).map(node => node.name).join(', ')}{nodes.length > 8 && `, and ${nodes.length - 8} more`}</span> : null;

export const Passives = ({ progress }: { progress: FollowProgress }) => {
    const { result, failed } = useGuideTree(progress);
    const [selected, select] = useState<TreeNode>();
    const known = progress.tree;
    const { scene, route } = result ?? {};
    const next = route?.at(-1);
    const added = scene?.nodes.filter(node => node.kind !== Kind.start && node.state === 'added') ?? [];
    const removed = scene?.nodes.filter(node => node.kind !== Kind.start && node.state === 'removed') ?? [];
    const stage = progress.build.guide.stages[progress.shownStage];
    const differentVersions = known?.treeVersion && stage.treeVersion && known.treeVersion !== stage.treeVersion;
    return (
        <Section title='Passives'>
            {!known ? <p>The almanac does not know which passives {progress.character} has. Save a version in <Link to='/builds'>Builds</Link> or let the <Link to='/log'>game log</Link> record your passive clicks. You can still choose a stage.</p> :
                <p>From {known.fromLog ? 'the game log (an estimate)' : 'your saved version'}, {formatDateTime(known.at)}. {known.fromLog && 'The log cannot tell which attribute or weapon set you picked.'}</p>}
            {differentVersions && <p className='quiet'>The saved tree and the guide use different tree versions. Some passives may have moved or changed.</p>}
            {failed && <p role='alert'>The passive tree could not be loaded. Reload this page to try again.</p>}
            {!failed && !scene && <p role='status'>Loading the passive tree…</p>}
            {scene && <>
                {!!(scene.unknown || scene.unknownBefore || known?.unknown) && <p className='quiet'>Some passives have no place on the bundled tree and do not count here.</p>}
                {scene.elsewhere > 0 && <p className='quiet'>{plural(scene.elsewhere, 'passive')} from a different ascendancy not drawn here.</p>}
                {known && <>
                    {next && route ? <><p><strong>Next:</strong> {next.name}, {plural(route.length, 'point')} away{next.weaponSet > 0 && ` in weapon set ${next.weaponSet}`}.</p>
                        <ol className='plain-list' aria-label='Passives to take in order'>{route.map(node => <li key={node.id}>{node.name}</li>)}</ol></> :
                        <p className='quiet'>No next notable or keystone could be worked out through this stage from your tree.</p>}
                    <p><strong>Still to take: {added.length}.</strong> <PassiveNames nodes={added} /></p>
                    <p><strong>Not in the guide: {removed.length}.</strong> <PassiveNames nodes={removed} /></p>
                    {!!scene.moved && <p className='quiet'>{plural(scene.moved, 'shared spot')} shown with a different weapon set in the guide.</p>}
                    <p className='quiet'>On the tree: kept is shared, added is still to take, and removed is not in the guide.</p>
                </>}
                <TreeCanvas scene={scene} matches={noMatches} selected={selected} onSelect={select} label='Guide passive tree. Arrow keys move it, plus and minus zoom.' />
            </>}
        </Section>
    );
};
