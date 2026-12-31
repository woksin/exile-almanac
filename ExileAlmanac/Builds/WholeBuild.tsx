import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { formatAmount, formatWhole, plural } from '../Ui/format';
import { Notice, QueryView } from '../Ui/QueryView';
import type { BuildSheet } from './BuildSheet';
import { describeGem } from './Changes';
import { WholeVersion } from './Listing/Listing';
import { PassiveNames } from './PassiveNames';
import { mainStatsFirst, statLabel } from './pobStats';

const CopyCode = ({ code }: { code: string }) => {
    const [message, setMessage] = useState('');
    const copy = async () => {
        try { await navigator.clipboard.writeText(code); setMessage('Copied. In Path of Building, open Import/Export Build and paste it there.'); }
        catch { setMessage('The browser did not allow copying. Select the code below and copy it yourself.'); }
    };
    return (
        <div style={{ margin: '0.8rem 0' }}>
            <Button size='small' label='Copy the code' onClick={() => void copy()} />
            <p role='status'>{message}</p>
            <textarea className='plain' rows={2} readOnly value={code} aria-label='The Path of Building code' spellCheck={false} onFocus={event => event.target.select()} />
        </div>
    );
};

const Sheet = ({ build }: { build: BuildSheet }) => (
    <>
        <div className='columns'>
            <div><h4>Gems</h4><ul className='facts'>{build.skills.map((group, index) => <li key={index}>{group.gems.map(describeGem).join(' + ')}{!group.enabled && <span className='quiet'> (switched off)</span>}</li>)}</ul></div>
            <div><h4>Items</h4>
                <ul className='facts'>{build.items.map(({ slot, item }) => (
                    <li key={slot}><details><summary><span className='quiet'>{slot}:</span> {item.name}{item.base && `, ${item.base}`}</summary><ul style={{ paddingLeft: '1rem' }}>{item.lines.map((line, index) => <li key={index}>{line}</li>)}</ul></details></li>
                ))}</ul>
                {build.unreadItems > 0 && <p>{plural(build.unreadItems, 'item')} could not be read.</p>}
            </div>
        </div>
        <h4>Passives</h4>
        <p>{formatWhole(build.passives.length)} in the code. Path of Building counts where the class and ascendancy start among them.</p>
        {build.passives.length > 0 && <p style={{ overflowWrap: 'anywhere' }}><PassiveNames ids={build.passives.map(passive => passive.id)} /></p>}
        {build.notes && <><h4>Notes in Path of Building</h4><p style={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere', maxWidth: '75ch' }}>{build.notes}</p></>}
        {build.stats.length > 0 && (
            <details><summary>Path of Building’s numbers</summary>
                <div className='table-scroll'><table className='ledger' style={{ width: 'auto' }}><tbody>{mainStatsFirst(build.stats).map(stat => <tr key={stat.name}><td>{statLabel(stat.name)}</td><td className='r'>{formatAmount(stat.value)}</td></tr>)}</tbody></table></div>
            </details>
        )}
    </>
);

/** Everything a version holds. Loaded only when it is opened, because a code is long. */
export const WholeBuild = ({ version }: { version: string }) => {
    const [found] = WholeVersion.use({ version: version as never });
    return (
        <QueryView result={found} empty={<Notice title='This version is gone'>It was removed.</Notice>}>
            {([saved]) => <><CopyCode code={saved.code} /><Sheet build={saved.build} /></>}
        </QueryView>
    );
};
