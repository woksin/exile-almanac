export interface CopiedItem { name: string; base: string; rarity: string; count: number }

const value = (lines: string[], label: string) => lines.find(line => line.startsWith(label))?.slice(label.length).trim() ?? '';

// The same rule as ItemText.cs: a sentence such as "You cannot use this item." is not a name, and puts the names in the next section.
const isNotice = (line: string) => /\.(?:\s|$)|^You cannot /.test(line);

const readOne = (text: string): CopiedItem | undefined => {
    const sections = text.split(/\r?\n-{8}/).map(section => section.split(/\r?\n/).map(line => line.trim()).filter(line => /[^-]/.test(line))).filter(section => section.length > 0);
    const lines = sections.flat();
    const [head = [], next = []] = sections;
    const rarity = value(head, 'Rarity:');
    const own = head.filter(line => !line.startsWith('Item Class:') && !line.startsWith('Rarity:') && !isNotice(line));
    const names = own.length === 0 && head.some(isNotice) ? next : own;
    if (!rarity || names.length === 0) return undefined;
    // "1,234/5,000": the game groups thousands with the system's separator, so drop everything but digits.
    const stack = value(lines, 'Stack Size:').split('/')[0].replace(/\D/g, '');
    return { name: names[0], base: names.length > 1 ? names[names.length - 1] : '', rarity, count: stack ? Number(stack) : 1 };
};

/** Reads one or more items as the game copies them with Ctrl+C. The backend parses again before it records anything. */
export const readCopiedItems = (text: string) =>
    text.split(/(?=^Item Class:)/m).map(readOne).filter((item): item is CopiedItem => item !== undefined);
