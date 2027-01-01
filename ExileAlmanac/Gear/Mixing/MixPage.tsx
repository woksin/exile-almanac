import { useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { allSlots, formatStat, slotLabels, statLabels } from '../gearLabels';
import { GearSlot } from '../GearSlot';
import { GearStat } from '../Reading/GearStat';
import { GearOfMyCharacters, type CharacterGear } from '../Worn/Worn';
import { MixFor, type GearMix, type MixForParameters } from './GearMix';
import { MixResults } from './MixResults';
import './mix.css';

const fields = [
    ['fire', GearStat.fireResistance], ['cold', GearStat.coldResistance], ['lightning', GearStat.lightningResistance],
    ['chaos', GearStat.chaosResistance], ['life', GearStat.life], ['energyShield', GearStat.energyShield], ['movementSpeed', GearStat.movementSpeed]
] as const;

const flexible = allSlots.filter(slot => slot !== GearSlot.mainHand && slot !== GearSlot.offHand);
const readNumber = (data: FormData, name: string) => {
    const value = data.get(name);
    return typeof value === 'string' && value.trim() && Number.isFinite(Number(value)) ? Number(value) : undefined;
};

const Minimums = ({ gear }: { gear: CharacterGear }) => (
    <div className='mix-minimums'>
        {fields.map(([name, stat], index) => {
            const resistance = gear.resistances.find(total => total.element === stat);
            const now = resistance ? Math.min(resistance.total, resistance.maximum) : gear.totals.find(total => total.stat === stat)?.value ?? 0;
            return <div className='field' key={name}>
                <label htmlFor={`mix-${name}`}>{statLabels[stat]}</label>
                <input id={`mix-${name}`} name={name} type='number' step='any' className='plain'
                    placeholder={index < 3 && resistance ? String(resistance.maximum) : 'No minimum'} aria-describedby={`mix-now-${name}`} />
                <small className='quiet' id={`mix-now-${name}`}>Now: {formatStat(stat, now)}</small>
            </div>;
        })}
    </div>
);

const Exclusions = ({ pieces, excluded }: { pieces: GearMix['sparePieces']; excluded: GearMix['sparePieces'] }) => (
    <details>
        <summary>Leave out pieces</summary>
        <div className='mix-checks'>
            {[...pieces, ...excluded].map(piece => <label key={String(piece.id)}>
                <input type='checkbox' name='excluded' value={String(piece.id)} defaultChecked={excluded.some(one => String(one.id) === String(piece.id))} /> {piece.name}
                {piece.wornBy && ` (worn by ${piece.wornBy})`}
            </label>)}
            {!pieces.length && !excluded.length && <p className='quiet'>No spare pieces to leave out.</p>}
        </div>
    </details>
);

const Mixer = ({ gear }: { gear: CharacterGear }) => {
    const [settings, setSettings] = useState<MixForParameters>({ character: gear.id });
    const [excluded, setExcluded] = useState<GearMix['sparePieces']>([]);
    const [result] = MixFor.use(settings);
    const mix = result.data;
    const pieces = (mix?.sparePieces ?? []).filter(piece => !excluded.some(one => String(one.id) === String(piece.id)));
    const submit = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        const data = new FormData(event.currentTarget);
        const omitted = data.getAll('excluded').map(String);
        setExcluded([...pieces, ...excluded].filter(piece => omitted.includes(String(piece.id))));
        setSettings({ character: gear.id, ...Object.fromEntries(fields.map(([name]) => [name, readNumber(data, name)])), level: readNumber(data, 'level'),
            locked: data.getAll('locked').join('|') || undefined, excluded: omitted.join('|') || undefined, includeOtherCharacters: data.has('includeOtherCharacters') || undefined });
    };
    return (
        <>
            <Section title='What you want to reach' note='Leave fire, cold and lightning blank to aim for the maximum you have now.'>
                {!gear.note && <p className='quiet'>Resistance numbers are from gear alone. <Link to={`/gear?character=${encodeURIComponent(gear.id)}&resistances=1`}>Type what comes from elsewhere on Gear</Link>.</p>}
                <p className='quiet'>Life, energy shield and movement speed count gear only. Weapon slots stay as they are.</p>
                <form className='mix-form' onSubmit={submit}>
                    <Minimums gear={gear} />
                    <div className='bar'>
                        <div className='field'><label htmlFor='mix-level'>Character level</label><input id='mix-level' name='level' className='plain' type='number' min='1' step='1' placeholder={gear.level > 0 ? String(gear.level) : 'Not known'} /></div>
                        <label><input type='checkbox' name='includeOtherCharacters' /> Include pieces worn by other characters</label>
                    </div>
                    {gear.level <= 0 && <p className='quiet'>Enter a level to include items with a readable level requirement.</p>}
                    <fieldset><legend>Slots to leave alone</legend><div className='mix-checks'>
                        {flexible.map(slot => <label key={slot}><input type='checkbox' name='locked' value={slot} /> {slotLabels[slot]}</label>)}
                    </div></fieldset>
                    <Exclusions pieces={pieces} excluded={excluded} />
                    <div><Button type='submit' label='Find mixes' /></div>
                </form>
            </Section>
            <QueryView result={{ ...result, data: mix?.character && !result.isPerforming ? [mix] : [] }} empty={<Notice title='No mix to show'>Choose a character and note what they wear on Gear.</Notice>}>
                {([shown]) => <MixResults mix={shown} />}
            </QueryView>
        </>
    );
};

export const MixPage = () => {
    const [params, setParams] = useSearchParams();
    const [characters] = GearOfMyCharacters.use();
    const gear = characters.data?.find(one => one.id === params.get('character')) ?? characters.data?.[0];
    return (
        <Page title='Mix your gear' lead='Find which pieces in your notebook can work together.' actions={gear &&
            <div className='field'><label htmlFor='mix-character'>Character</label><select id='mix-character' className='plain' value={gear.id}
                onChange={event => setParams({ character: event.target.value })}>{characters.data.map(one => <option key={one.id}>{one.id}</option>)}</select></div>}>
            <QueryView result={{ ...characters, data: gear ? [gear] : [] }} empty={<Notice title='No characters yet' actions={<Link to='/log'>Go to the game log</Link>}>Say which character is yours, then note what they wear on Gear.</Notice>}>
                {([shown]) => <Mixer key={shown.id} gear={shown} />}
            </QueryView>
        </Page>
    );
};
