import { useState } from 'react';
import { Link, Route, Routes, useSearchParams } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { formatDateTime } from '../Ui/format';
import { Figure, Figures, Page, Section } from '../Ui/Page';
import { Notice, QueryView } from '../Ui/QueryView';
import { formatStat, statLabels } from './gearLabels';
import { HistorySection } from './HistorySection';
import { MixPage } from './Mixing/MixPage';
import { GearStat } from './Reading/GearStat';
import { ResistanceForm } from './ResistanceForm';
import { ResistanceTable } from './ResistanceTable';
import { TrySection } from './TrySection';
import { type CharacterGear, GearOfMyCharacters } from './Worn/Worn';
import { WornSection } from './WornSection';

const figures = [GearStat.life, GearStat.mana, GearStat.energyShield, GearStat.strength, GearStat.dexterity, GearStat.intelligence, GearStat.movementSpeed];

const noteText = ({ note, noteLevel }: CharacterGear) => {
    if (!note) return 'The game log does not hold resistances. Type what the character panel shows to see how far you are from the maximum.';
    const when = `${formatDateTime(note.at)}${noteLevel > 0 ? `, at level ${noteLevel}` : ''}`;
    return note.fromPanel
        ? `Worked out from the character panel numbers you typed on ${when}. Type them again after new passives, a new act, or if you add an item you already wore then.`
        : `Uses the penalty of ${note.penalty}% and the other sources you typed on ${when}. Type them again after new passives or a new act.`;
};

const Gear = ({ gear }: { gear: CharacterGear }) => {
    const [params] = useSearchParams();
    const [typing, setTyping] = useState(params.get('resistances') === '1');
    const total = (stat: GearStat) => gear.totals.find(one => one.stat === stat)?.value ?? 0;
    return (
        <>
            <p><Link to={`/gear/mix?character=${encodeURIComponent(gear.id)}`}>Mix your gear</Link></p>
            <Section title='Resistances against the maximum'>
                <ResistanceTable resistances={gear.resistances} />
                <p className='quiet' style={{ margin: '0.75rem 0' }}>{noteText(gear)} The maximum is 75%, plus what your gear adds to it. A maximum from passives is not counted.</p>
                <Button outlined label={gear.note ? 'Type new numbers' : 'Type your numbers'} aria-expanded={typing} onClick={() => setTyping(!typing)} />
                {typing && <ResistanceForm character={gear.id} onDone={() => setTyping(false)} />}
            </Section>
            <Section title='What your gear adds up to' note='Gear only. Passives, level, percentage increases and bonuses with a condition are not counted.'>
                <Figures>{figures.map(stat => <Figure key={stat} label={statLabels[stat]} value={formatStat(stat, total(stat))} />)}</Figures>
            </Section>
            <WornSection gear={gear} />
            <TrySection character={gear.id} wornSlots={gear.worn.map(item => item.slot)} />
            <HistorySection history={gear.history} />
        </>
    );
};

const GearOverview = () => {
    const [params] = useSearchParams();
    const [chosen, setChosen] = useState(params.get('character') ?? '');
    const [characters] = GearOfMyCharacters.use();
    const gear = characters.data?.find(one => one.id === chosen) ?? characters.data?.[0];
    return (
        <Page
            title='Gear'
            lead={gear ? `${gear.id}${gear.level > 0 ? `, level ${gear.level}` : ''}. Totals count gear only, read from the items you copied.` : 'What your characters wear and wore.'}
            actions={characters.data?.length > 1 && <div className='field'><label htmlFor='gear-character'>Character</label><select id='gear-character' className='plain' value={gear?.id} onChange={event => setChosen(event.target.value)}>{characters.data.map(one => <option key={one.id}>{one.id}</option>)}</select></div>}
        >
            <QueryView result={{ ...characters, data: gear ? [gear] : [] }} empty={<Notice title='No characters yet' actions={<Link to='/log'>Go to the game log</Link>}>Say which character is yours first, then put items in its slots here.</Notice>}>
                {([shown]) => <Gear key={shown.id} gear={shown} />}
            </QueryView>
        </Page>
    );
};

export const GearPage = () => <Routes><Route index element={<GearOverview />} /><Route path='mix' element={<MixPage />} /></Routes>;
