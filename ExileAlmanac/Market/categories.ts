const labels: Record<string, string> = { SoulCores: 'Soul Cores', UncutGems: 'Uncut Gems', LineageGems: 'Lineage Gems', New: 'New items' };
export const categoryLabel = (category: string) => labels[category] ?? category;
