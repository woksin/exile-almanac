import { Link } from 'react-router-dom';
import { plural } from '../../Ui/format';
import { type FollowProgress, ProgressWhilePlaying } from './Progress/Progress';
import { useGuideTree } from './useGuideTree';

const NextForGuide = ({ progress }: { progress: FollowProgress }) => {
    const { result } = useGuideTree(progress);
    const next = result?.route.at(-1);
    return next && result ? <p><Link to={`/follow?character=${encodeURIComponent(progress.character)}`}>Next passive: {next.name}</Link>, {plural(result.route.length, 'point')} away.</p> : null;
};

export const NextPassive = () => {
    const [query] = ProgressWhilePlaying.use();
    const progress = query.data?.[0];
    return progress?.tree ? <NextForGuide progress={progress} /> : null;
};
