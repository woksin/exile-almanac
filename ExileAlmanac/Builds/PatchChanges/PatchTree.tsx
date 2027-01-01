import { useMemo, useState } from 'react';
import { describeNode, TreeCanvas } from '../Growing/TreeCanvas';
import type { Scene, TreeNode } from '../Growing/tree';

const noSearch = new Set<TreeNode>();

export const PatchTree = ({ scene, numbers }: { scene: Scene; numbers: ReadonlySet<number> }) => {
    const [selected, setSelected] = useState<TreeNode>();
    const marked = useMemo(() => new Set(scene.nodes.filter(node => numbers.has(node.id) || numbers.has(node.otherId))), [scene, numbers]);
    const told = scene.nodes.find(node => node.id === selected?.id);
    return (
        <>
            <ul className='tree-legend plain-list'><li className='patch-change'>Changed in this patch, with a dashed square</li></ul>
            {marked.size < numbers.size && <p className='quiet'>Some of these passives do not appear in this drawing. Read their changes below.</p>}
            <TreeCanvas scene={scene} matches={noSearch} patchMarks={marked} selected={selected} onSelect={setSelected}
                label='Passive tree marked with patch changes. The arrow keys move it, plus and minus zoom. The changed passives are listed after it.' />
            <p role='status' className='quiet'>{told && `${told.name}: ${describeNode(told)}${marked.has(told) ? ', changed in this patch' : ''}.`}</p>
        </>
    );
};
