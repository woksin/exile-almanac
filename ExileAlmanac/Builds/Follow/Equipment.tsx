import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { priceCanConvert } from '../../Gear/Wanted/FoundForm';
import { WishForm } from '../../Gear/Wanted/WishForm';
import { useMarket } from '../../Market/useMarket';
import { Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { plural } from '../../Ui/format';
import { GearForGuide, type GuideSlot } from './Equipment/Equipment';
import { GuideSetSelect } from './GuideSetSelect';
import type { FollowProgress } from './Progress/Progress';

const GuideWish = ({ slot, character, characters, done }: { slot: GuideSlot; character: string; characters: string[]; done: () => void }) => {
    const { money, prices } = useMarket();
    const draft = { name: slot.wishName, itemClass: slot.item.class, modifiers: slot.lines.map(line => ({ words: line.pattern, minimum: line.value, required: false })) };
    return <>
        {!slot.item.class && <p className='quiet'>The guide does not say which item class this is. Enter it as the game copies it.</p>}
        <WishForm draft={draft} character={character} characters={characters} money={money} canConvert={unit => priceCanConvert(prices.data, unit)} onDone={done} />
    </>;
};

export const Equipment = ({ progress, characters }: { progress: FollowProgress; characters: string[] }) => {
    const { character, build, shownStage } = progress;
    const [items] = GearForGuide.use({ character });
    const { guide } = build;
    const stage = guide.stages[shownStage];
    const [alternate, lookAt] = useState<number>();
    const [draft, startDraft] = useState<string>();
    const index = alternate ?? stage.itemSet ?? undefined;
    const select = (set: number | undefined) => { lookAt(set); startDraft(undefined); };
    const unread = stage.unreadJewels + (index === undefined ? 0 : guide.itemSets[index]?.unreadItems ?? 0);
    return (
        <Section title='Items'>
            <p>Compared with what you have marked as worn or kept in <Link to='/gear'>Gear</Link>. A rare item is compared using the first number on each modifier line.</p>
            <GuideSetSelect kind='item' sets={guide.itemSets} paired={stage.itemSet} selected={index} pick={select} />
            {!!unread && <p className='quiet'>{plural(unread, 'item')} in the code could not be read.</p>}
            <QueryView result={items} empty={<Notice title='No gear comparison yet'>If the guide was just changed, wait for the items or reload the page.</Notice>}>
                {rows => {
                    const compared = rows.find(row => String(row.revision) === String(build.revision));
                    if (!compared) return <p role='status'>Loading the items for this guide…</p>;
                    const slots = [...(index === undefined ? [] : compared.sets[index]?.slots ?? []), ...(compared.jewels[shownStage]?.slots ?? [])];
                    if (slots.length === 0) return <p className='quiet'>No items to show for this selection.</p>;
                    return <ul className='plain-list'>{slots.map((slot, at) => {
                        const key = `${at}:${slot.slot}`;
                        return <li key={key}>
                            <p style={{ overflowWrap: 'anywhere' }}><strong>{slot.slot}: {slot.item.name}</strong><br />
                                {slot.worn ? `Wearing ${slot.worn}.` : slot.wornSlotKnown ? 'Nothing marked as worn in this slot.' : 'Gear does not track what is worn in this slot.'}
                                {slot.item.rarity === 'Rare' && slot.worn && ` ${slot.linesMet} of ${slot.lines.length} guide lines met.`}
                                {slot.item.rarity === 'Unique' && ` ${slot.wornUnique ? 'Wearing this unique.' : slot.keptUnique ? 'This unique is in your notebook.' : 'No unique by this name found in your gear.'}`}
                            </p>
                            {slot.lines.length > 0 && <details><summary>Guide modifiers</summary><ul>{slot.lines.map((line, index) => <li key={index}>{line.text}</li>)}</ul></details>}
                            {slot.openWish ? <p><Link to='/wanted'>Already wanted: {slot.wishName}</Link></p> : <p>
                                <Button size='small' text label={draft === key ? 'Cancel wish' : 'Add to wanted'} aria-label={`${draft === key ? 'Cancel wish for' : 'Add to wanted:'} ${slot.slot}`} onClick={() => startDraft(draft === key ? undefined : key)} />
                            </p>}
                            {!slot.openWish && draft === key && <GuideWish slot={slot} character={character} characters={characters} done={() => startDraft(undefined)} />}
                        </li>;
                    })}</ul>;
                }}
            </QueryView>
        </Section>
    );
};
