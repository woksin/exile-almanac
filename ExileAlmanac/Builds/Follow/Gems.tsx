import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Section } from '../../Ui/Page';
import { formatDateTime } from '../../Ui/format';
import type { LinkedGem } from '../BuildSheet';
import { GuideSetSelect } from './GuideSetSelect';
import type { FollowProgress } from './Progress/Progress';

const gemText = (gem: LinkedGem) => `${gem.name}${gem.level > 0 ? `, level ${gem.level}` : ''}${gem.enabled ? '' : ' (off in the code)'}`;

export const Gems = ({ progress }: { progress: FollowProgress }) => {
    const { guide } = progress.build;
    const paired = guide.stages[progress.shownStage].gemSet;
    const [alternate, lookAt] = useState<number>();
    const index = alternate ?? paired ?? undefined;
    const groups = index === undefined ? undefined : guide.gemSets[index]?.skills;
    return (
        <Section title='Gems'>
            <GuideSetSelect kind='gem' sets={guide.gemSets} paired={paired} selected={index} pick={lookAt} />
            {progress.gemsAt ? <p>Compared with the version dated {formatDateTime(progress.gemsAt)} in <Link to='/builds'>Builds</Link>. The game log does not record gems.</p> :
                <p>Save your own version in <Link to='/builds'>Builds</Link> to compare your gems. For now, these are just the guide's gems.</p>}
            {groups?.length === 0 && <p className='quiet'>No gems are listed in this set.</p>}
            <ul className='plain-list'>{groups?.map((group, at) => {
                const mine = progress.gems.filter(other => other.skill === group.skill);
                const ordered = [...group.gems].sort((left, right) => Number(left.support) - Number(right.support));
                return <li key={at}>
                    <ul className='plain-list' aria-label={`Gem group ${at + 1}${group.enabled ? '' : ', off in the code'}`}>{ordered.map((gem, index) => {
                        const have = mine.flatMap(other => other.gems).find(other => other.name === gem.name && other.support === gem.support);
                        return <li key={`${index}:${gem.name}`} style={gem.support ? { marginInlineStart: '1rem' } : undefined}>
                            {gem.support ? gemText(gem) : <strong>{gemText(gem)}</strong>}
                            {index === 0 && !group.enabled && <span className='quiet'> (group off in the code)</span>}
                            {progress.gemsAt && <span className='quiet'>{have ? ` · saved${have.level > 0 ? ` at level ${have.level}` : ''}` : ' · not in this saved group'}</span>}
                        </li>;
                    })}</ul>
                </li>;
            })}</ul>
        </Section>
    );
};
