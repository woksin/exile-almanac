import { useEffect, useMemo, useState } from 'react';
import { loadTree, type TreeData } from '../Growing/tree';
import type { FollowProgress } from './Progress/Progress';
import { guideTree } from './guideTree';

export const useGuideTree = (progress: FollowProgress, enabled = true) => {
    const [tree, setTree] = useState<TreeData>();
    const [failed, setFailed] = useState(false);
    useEffect(() => {
        if (!enabled) return;
        let active = true;
        void loadTree().then(data => { if (active) setTree(data); }, () => { if (active) setFailed(true); });
        return () => { active = false; };
    }, [enabled]);
    return { result: useMemo(() => tree && guideTree(tree, progress), [tree, progress]), failed };
};
