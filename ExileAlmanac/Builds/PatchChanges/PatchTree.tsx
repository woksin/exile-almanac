import { useMemo, useState } from 'react';
import { describeNode, TreeCanvas } from '../Growing/TreeCanvas';
import type { Scene, TreeNode } from '../Growing/tree';

const noSearch = new Set<TreeNode>();

/** The same tree without the comparison with another version, which has nothing to do with the patch. */
const asTaken = (scene: Scene): Scene => {
    const plain = new Map(scene.nodes.map(node => [node, { ...node, state: node.state === 'free' || node.state === 'removed' ? 'free' as const : 'kept' as const }]));
    return { ...scene, nodes: [...plain.values()], links: scene.links.map(link => ({ ...link, from: plain.get(link.from) ?? link.from, to: plain.get(link.to) ?? link.to })) };
};

export const PatchTree = ({ scene: compared, numbers }: { scene: Scene; numbers: ReadonlySet<number> }) => {
    const scene = useMemo(() => asTaken(compared), [compared]);
    const [selected, setSelected] = useState<TreeNode>();
    const marked = useMemo(() => new Set(scene.nodes.filter(node => numbers.has(node.id) || numbers.has(node.otherId))), [scene, numbers]);
    const told = scene.nodes.find(node => node.id === selected?.id);
    return (
        <>
            <ul className='tree-legend plain-list'><li className='kept'>Taken</li><li className='patch-change'>Changed in this patch, with a dashed square</li></ul>
            {marked.size < numbers.size && <p className='quiet'>Some of these passives do not appear in this drawing. Read their changes below.</p>}
            <TreeCanvas scene={scene} matches={noSearch} patchMarks={marked} selected={selected} onSelect={setSelected}
                label='Passive tree marked with patch changes. The arrow keys move it, plus and minus zoom. The changed passives are listed after it.' />
            <p role='status' className='quiet'>{told && `${told.name}: ${describeNode(told)}${marked.has(told) ? ', changed in this patch' : ''}.`}</p>
        </>
    );
};
