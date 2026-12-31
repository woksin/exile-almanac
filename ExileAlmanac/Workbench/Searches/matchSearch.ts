export interface SearchTerm { text: string; pattern: string; negated: boolean; error?: string }
export interface TermMatch extends SearchTerm { line?: string; passes: boolean }

/** Splits a search the way the game does: spaces separate terms that must all match, quotes keep a term together, and ! excludes. */
export const readTerms = (search: string): SearchTerm[] =>
    (search.match(/!?"[^"]*"?|\S+/g) ?? []).map(text => {
        const inner = text.replace(/^(!?)"([^"]*)"?$/, '$1$2');
        const negated = inner.startsWith('!');
        const pattern = negated ? inner.slice(1) : inner;
        try {
            new RegExp(pattern, 'i');
            return { text, pattern, negated };
        } catch {
            return { text, pattern, negated, error: 'This is not a valid pattern. Check that brackets are closed.' };
        }
    });

/** Tests a copied item against each term, line by line. */
export const matchSearch = (search: string, item: string): TermMatch[] => {
    const lines = item.split(/\r?\n/);
    return readTerms(search).map(term => {
        if (term.error) return { ...term, passes: false };
        const line = lines.find(candidate => new RegExp(term.pattern, 'i').test(candidate));
        return { ...term, line, passes: term.negated ? line === undefined : line !== undefined };
    });
};
