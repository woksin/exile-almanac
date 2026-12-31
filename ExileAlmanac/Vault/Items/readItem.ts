export interface CopiedItem { name: string; base: string; rarity: string; count: number }

const value = (lines: string[], label: string) => lines.find(line => line.startsWith(label))?.slice(label.length).trim() ?? '';

const readOne = (text: string): CopiedItem | undefined => {
    const lines = text.split(/\r?\n/).map(line => line.trim()).filter(Boolean);
    const rarity = value(lines, 'Rarity:');
    const end = lines.findIndex(line => line.startsWith('---'));
    const names = lines.slice(0, end < 0 ? undefined : end).filter(line => !line.startsWith('Item Class:') && !line.startsWith('Rarity:'));
    if (!rarity || names.length === 0) return undefined;
    // "1,234/5,000": the game groups thousands with the system's separator, so drop everything but digits.
    const stack = value(lines, 'Stack Size:').split('/')[0].replace(/\D/g, '');
    return { name: names[0], base: names.length > 1 ? names[names.length - 1] : '', rarity, count: stack ? Number(stack) : 1 };
};

/** Reads one or more items as the game copies them with Ctrl+C. The backend parses again before it records anything. */
export const readCopiedItems = (text: string) =>
    text.split(/(?=^Item Class:)/m).map(readOne).filter((item): item is CopiedItem => item !== undefined);
