const labels: Record<string, string> = {
    SoulCores: 'Soul Cores', UncutGems: 'Uncut Gems', LineageSupportGems: 'Lineage Gems', UniqueWeapons: 'Unique weapons', UniqueArmours: 'Unique armour',
    UniqueAccessories: 'Unique accessories', UniqueFlasks: 'Unique flasks', UniqueCharms: 'Unique charms', UniqueJewels: 'Unique jewels', UniqueTablets: 'Unique tablets', UniqueSanctumRelics: 'Unique relics'
};
export const categoryLabel = (category: string) => labels[category] ?? category;
export const isUnique = (category: string) => category.startsWith('Unique');
