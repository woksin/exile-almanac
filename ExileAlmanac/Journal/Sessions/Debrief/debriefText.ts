import { formatAmount, formatDateTime, formatDuration, formatPercent, formatTime, plural } from '../../../Ui/format';
import { ComparedMeasure, type DebriefEntry, type HeldPriceMove, type PlayComparison, type PlayDebrief } from './index';

export const periodName = (week: boolean) => week ? 'week' : 'session';

export const characters = (debrief: PlayDebrief) => debrief.characters.length === 0
    ? 'The log did not identify a claimed character.'
    : `Character: ${debrief.characters.join(', ')}.${debrief.characterUncertain ? ' Some visits may belong to a different character.' : ''}`;

export const totals = (debrief: PlayDebrief) => `${formatDuration(debrief.seconds)} played, ${plural(debrief.maps, 'map')} visited, ${plural(debrief.deaths, 'death')}.`;

export const entryTime = (entry: DebriefEntry, week: boolean) => week ? formatDateTime(entry.at) : formatTime(entry.at);

export const entryFacts = (entry: DebriefEntry) => [
    formatDuration(entry.seconds),
    entry.deaths > 0 && plural(entry.deaths, 'death'),
    entry.levels.length > 0 && `${plural(entry.levels.length, 'level')} gained (${entry.levels.join(', ')})`,
    ...entry.rewards
].filter(Boolean).join('; ');

export const comparison = (change: PlayComparison, week: boolean) => {
    switch (change.measure) {
        case ComparedMeasure.duration:
            return `${change.recorded > change.typical ? 'Longer' : 'Shorter'} than usual: ${formatDuration(change.recorded)} compared with a median of ${formatDuration(change.typical)} over ${change.sample} earlier ${periodName(week)}s.`;
        case ComparedMeasure.deaths:
            return `${change.recorded > change.typical ? 'More' : 'Fewer'} deaths than usual: ${change.recorded} compared with a median of ${change.typical} over ${change.sample} earlier ${periodName(week)}s.`;
        case ComparedMeasure.mapTime:
            return `${change.newBest ? 'Shortest time recorded' : 'Less time than usual'} in ${change.name} (area level ${change.level}): ${formatDuration(change.recorded)} compared with a median of ${formatDuration(change.typical)} over ${change.sample} earlier runs of this map at the same level on the same character. This counts time inside the map in finished sessions, not a clear time.`;
        case ComparedMeasure.levelTime:
            return `${change.name} took ${formatDuration(change.recorded)} of identified play to reach level ${change.level} from the level before, compared with a median of ${formatDuration(change.typical)} across ${change.sample} earlier levels on that character.`;
    }
};

export const comparisonNotes = (debrief: PlayDebrief, week: boolean) => [
    debrief.isPartial && `This ${periodName(week)} has not ended. Its play time and deaths are not compared with finished ${periodName(week)}s.`,
    !debrief.hasPriorPeriods && `There are fewer than three earlier ${periodName(week)}s to compare play time and deaths with.`,
    debrief.comparisons.length === 0 && 'Nothing stood out in the comparisons there was enough history to make.'
].filter((note): note is string => typeof note === 'string');

export const priceNote = (debrief: PlayDebrief) => debrief.league
    ? `Prices are for ${debrief.league}, the league selected on the price board. The log does not identify the league you played. These are recorded moves during play, using the last vault count at the time of each move. Older history may only have the last price of each day.`
    : 'Choose a league on the price board and count your vault to look for price moves during play.';

export const noPriceMoves = 'No comparable price moves for counted items were recorded during this play.';

export const moveSize = (move: HeldPriceMove) => `${formatPercent(move.after / move.before - 1)} (${formatAmount(move.before)} to ${formatAmount(move.after)} Divine Orbs each, ${formatDateTime(move.at)})`;

export const questions = (debrief: PlayDebrief) => [
    debrief.comparisons.some(change => change.measure === ComparedMeasure.deaths && change.recorded > change.typical)
        ? 'What were you trying when the deaths happened?'
        : debrief.comparisons.some(change => change.measure === ComparedMeasure.mapTime)
            ? 'What was different about how you ran that map?'
            : debrief.comparisons.some(change => change.measure === ComparedMeasure.levelTime)
                ? 'What did you spend time on between those two levels?'
                : 'Which part of this play would you do differently next time?',
    debrief.priceMoves.length > 0 ? 'Do any of the price moves change what you want to keep?' : 'What would you like to learn from your next session?'
];

export const sessionPath = (id: string) => `/sessions/${encodeURIComponent(id)}`;
export const pricePath = (id: string) => `/prices/${encodeURIComponent(id)}`;

// Names and areas can come from the log. Keep them as text, not Markdown or YAML syntax.
const plain = (value: string) => value.replace(/\s+/g, ' ').replace(/[\\`*_{}[\]<>|]/g, '\\$&');
const yamlString = (value: string) => JSON.stringify(value).replace(/\u0085/g, '\\u0085').replace(/\u2028/g, '\\u2028').replace(/\u2029/g, '\\u2029');
const section = (title: string, lines: string[]) => [`## ${title}`, '', ...lines, ''];

export const asMarkdown = (debrief: PlayDebrief, week: boolean, source: string) => [
    '---',
    `date: ${debrief.date}`,
    `character: [${debrief.characters.map(yamlString).join(', ')}]`,
    `league: ${debrief.league ? yamlString(debrief.league) : 'null'}`,
    'league_source: price board',
    `duration: ${debrief.seconds}`,
    'duration_unit: seconds',
    `maps: ${debrief.maps}`,
    `deaths: ${debrief.deaths}`,
    '---', '',
    `# ${week ? 'Week' : 'Session'} debrief: ${debrief.date}`, '',
    `[Open in Exile Almanac](<${source}>)`, '',
    totals(debrief), '', plain(characters(debrief)), '',
    ...section('What happened', debrief.entries.map(entry => {
        const name = plain(entry.name);
        const area = week ? `[${name}](<${new URL(sessionPath(String(entry.sessionId)), source).href}>)` : name;
        return `- ${entryTime(entry, week)}: ${area}. ${plain(entryFacts(entry))}`;
    })),
    ...section('What stood out', [...comparisonNotes(debrief, week).map(plain), ...debrief.comparisons.map(change => `- ${plain(comparison(change, week))}`)]),
    ...section('Prices while playing', [plain(priceNote(debrief)), '', ...(debrief.priceMoves.length === 0 ? [noPriceMoves] :
        debrief.priceMoves.map(move => `- [${plain(move.name)}](<${new URL(pricePath(move.itemId), source).href}>): ${moveSize(move)}`))]),
    ...section('Questions to think about', questions(debrief).map(question => `- ${question}`))
].join('\n');
