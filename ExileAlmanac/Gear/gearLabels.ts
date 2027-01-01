import { GearSlot } from './GearSlot';
import { ItemPlace } from './Notebook/ItemPlace';
import { GearStat } from './Reading/GearStat';

export const slotLabels: Record<GearSlot, string> = {
    [GearSlot.unknown]: '', [GearSlot.mainHand]: 'Main hand', [GearSlot.offHand]: 'Off hand', [GearSlot.helmet]: 'Helmet', [GearSlot.bodyArmour]: 'Body armour',
    [GearSlot.gloves]: 'Gloves', [GearSlot.boots]: 'Boots', [GearSlot.belt]: 'Belt', [GearSlot.amulet]: 'Amulet', [GearSlot.leftRing]: 'Left ring', [GearSlot.rightRing]: 'Right ring'
};

export const allSlots = [
    GearSlot.mainHand, GearSlot.offHand, GearSlot.helmet, GearSlot.bodyArmour, GearSlot.gloves, GearSlot.boots, GearSlot.belt, GearSlot.amulet, GearSlot.leftRing, GearSlot.rightRing
];

export const placeLabels: Record<ItemPlace, string> = {
    [ItemPlace.unknown]: '', [ItemPlace.kept]: 'Kept', [ItemPlace.worn]: 'Worn', [ItemPlace.offered]: 'Offered for sale', [ItemPlace.sold]: 'Sold'
};

export const statLabels: Record<GearStat, string> = {
    [GearStat.unknown]: '', [GearStat.fireResistance]: 'Fire resistance', [GearStat.coldResistance]: 'Cold resistance', [GearStat.lightningResistance]: 'Lightning resistance',
    [GearStat.chaosResistance]: 'Chaos resistance', [GearStat.maximumFireResistance]: 'Maximum fire resistance', [GearStat.maximumColdResistance]: 'Maximum cold resistance',
    [GearStat.maximumLightningResistance]: 'Maximum lightning resistance', [GearStat.maximumChaosResistance]: 'Maximum chaos resistance', [GearStat.life]: 'Life',
    [GearStat.mana]: 'Mana', [GearStat.energyShield]: 'Energy shield', [GearStat.strength]: 'Strength', [GearStat.dexterity]: 'Dexterity',
    [GearStat.intelligence]: 'Intelligence', [GearStat.movementSpeed]: 'Movement speed'
};

const isPercent = (stat: GearStat) => stat <= GearStat.maximumChaosResistance || stat === GearStat.movementSpeed;
const amount = new Intl.NumberFormat('en-GB', { maximumFractionDigits: 2 });

export const formatStat = (stat: GearStat, value: number) => `${value < 0 ? '−' : ''}${amount.format(Math.abs(value))}${isPercent(stat) ? '%' : ''}`;

/** The same with a plus sign, for a change. */
export const formatChange = (stat: GearStat, value: number) => `${value > 0 ? '+' : ''}${formatStat(stat, value)}`;
export const formatDifference = (value: number) => formatChange(GearStat.life, value);

/** Whether pasted text is an item copied in the game. */
export const isCopiedItem = (text: string) => /^Rarity:/m.test(text);

/** The words of a wished modifier, such as "to maximum Life", as a name on its own. */
export const wishedStat = (words: string) => {
    const name = words.replace(/^to /, '');
    return name.charAt(0).toUpperCase() + name.slice(1);
};
