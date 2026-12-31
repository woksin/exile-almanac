import type { Money } from '../../Market/units';
import { formatAmount, formatDuration, formatPercent, formatTime, formatWhole, plural } from '../../Ui/format';
import { drawDays, drawDial, drawLengths, drawLine, drawStairs, drawTally, type Picture, type Tone } from './pictures';
import type { Climb, DayPlayed, LeagueStory, PriceMeanwhile } from './Story';

/** One idea: a lead that reads on into a large figure, and what is true about it. */
export interface StoryCard { id: string; tone: Tone; lead: string; figure: string; text: string; picture?: Picture; rows?: [string, string][] }

const hour = 3600;
const dayNames = new Intl.DateTimeFormat('en-GB', { weekday: 'long', day: 'numeric', month: 'long' });
const formatDay = (value: Date) => dayNames.format(new Date(value));
const formatHour = (value: number) => `${String(value % 24).padStart(2, '0')}:00`;
const formatLong = (seconds: number) => seconds >= 48 * hour ? plural(Math.round(seconds / (24 * hour)), 'day') : formatDuration(seconds);
const formatHours = (seconds: number) => seconds >= 10 * hour ? plural(Math.round(seconds / hour), 'hour') : formatDuration(seconds);
const share = (part: number, all: number) => `${Math.round(part / all * 100)}%`;
const sentences = (...parts: (string | false | undefined)[]) => parts.filter(Boolean).join(' ');
const join = (parts: string[]) => parts.length < 2 ? parts.join('') : `${parts.slice(0, -1).join(', ')} and ${parts[parts.length - 1]}`;

const played = (story: LeagueStory): StoryCard | false => story.seconds >= hour && {
    id: 'played', tone: '--verdigris', lead: 'So far you have played', figure: formatHours(story.seconds),
    text: sentences(
        `That is ${formatDuration(story.seconds / story.days.length)} on each of the ${plural(story.days.length, 'day')} you played.`,
        story.townSeconds > story.seconds * 0.05 && `You spent ${formatDuration(story.townSeconds)} of it in towns and hideouts, ${share(story.townSeconds, story.seconds)} of everything.`),
    picture: drawDays(story.days, '--verdigris')
};

const clock = (story: LeagueStory): StoryCard | false => {
    const busiest = story.hours.indexOf(Math.max(...story.hours));
    const night = story.hours.slice(0, 5).reduce((sum, seconds) => sum + seconds, 0);
    return story.seconds >= 5 * hour && story.days.length >= 3 && {
        id: 'clock', tone: '--brass', lead: 'Your hour begins at', figure: formatHour(busiest),
        text: sentences(
            `Between ${formatHour(busiest)} and ${formatHour(busiest + 1)} you played more than in any other hour of the day: ${formatDuration(story.hours[busiest])} in all.`,
            night >= hour ? `Another ${formatDuration(night)} went by between midnight and five in the morning.`.replace('Another', busiest < 5 ? 'In all,' : 'Another') : 'You are hardly ever here after midnight.'),
        picture: drawDial(story.hours, '--brass')
    };
};

const beginning = ({ first, last, areas }: LeagueStory): StoryCard | false => !!first && !!last && {
    id: 'beginning', tone: '--kind-campaign', lead: 'It began in', figure: first.name,
    text: sentences(
        `That was ${formatDay(first.at)}, at ${formatTime(first.at)}.`,
        last.name === first.name ? 'It is also the last place you were seen outside town.' : `The last place you were seen outside town is ${last.name}.`,
        `You have walked through ${plural(areas, 'different area')}.`)
};

const maps = (story: LeagueStory): StoryCard | false => story.maps >= 5 && {
    id: 'maps', tone: '--kind-map', lead: 'You opened', figure: plural(story.maps, 'map'),
    text: sentences(
        `Half of them took ${formatDuration(story.usualMapSeconds)} or less.`,
        story.deaths === 0 ? 'You have not died once, there or anywhere else.' : `For every death, anywhere, you opened ${formatAmount(story.maps / story.deaths)} maps.`),
    picture: drawTally(story.maps, '--kind-map')
};

const favourite = ({ favourite: place, seconds }: LeagueStory): StoryCard | false => {
    if (!place) return false;
    let covered = 0;
    let sum = 0;
    for (const next of place.next) {
        sum += next;
        if (sum > place.seconds) break;
        covered++;
    }
    return {
        id: 'favourite', tone: '--kind-trial', lead: 'No place kept you longer than', figure: place.name,
        text: sentences(
            `${formatDuration(place.seconds)} over ${plural(place.stays, 'visit')}, ${share(place.seconds, seconds)} of all your time.`,
            covered >= 2 && `That is more than the next ${covered} areas together.`),
        picture: drawLengths([place.seconds, ...place.next], '--kind-trial')
    };
};

const deadliest = ({ deadliest: place, deaths }: LeagueStory): StoryCard | false => !!place && {
    id: 'deadliest', tone: '--vermilion', lead: `${plural(place.deaths, 'time')} you died in`, figure: place.name,
    text: sentences(
        `Usually about ${formatDuration(place.secondsIn)} after walking in.`,
        deaths > place.deaths ? `That is ${share(place.deaths, deaths)} of your ${formatWhole(deaths)} deaths.` : 'You have not died anywhere else.',
        place.returnedAfter ? 'You went back, and came out alive.' : 'You have not come out of it alive since.'),
    picture: drawTally(place.deaths, '--vermilion')
};

const longest = ({ longest: session }: LeagueStory): StoryCard | false => {
    if (!session) return false;
    const seconds = (new Date(session.endedAt).getTime() - new Date(session.startedAt).getTime()) / 1000;
    return {
        id: 'longest', tone: '--kind-endgame', lead: 'Once you sat down and stayed for', figure: formatDuration(seconds),
        text: sentences(
            `From ${formatTime(session.startedAt)} on ${formatDay(session.startedAt)} until ${formatTime(session.endedAt)}, through ${plural(session.areas, 'area')}${session.deaths > 0 ? ` and ${plural(session.deaths, 'death')}` : ' without dying'}.`,
            `Your usual session is ${formatDuration(session.usualSeconds)}.`),
        picture: drawLengths([seconds, session.usualSeconds], '--kind-endgame')
    };
};

const happened = (day: DayPlayed) => join([
    formatDuration(day.seconds), ...day.maps > 0 ? [plural(day.maps, 'map')] : [], ...day.levels > 0 ? [`${plural(day.levels, 'level')} gained`] : [], day.deaths > 0 ? plural(day.deaths, 'death') : 'no deaths'
]);

const bestDay = ({ bestDay: best, days }: LeagueStory): StoryCard | false => !!best && {
    id: 'best-day', tone: '--verdigris', lead: 'Your best day was', figure: formatDay(best.day),
    text: `${happened(best)}. No other day of an hour or more had fewer deaths for the time you played.`,
    picture: drawDays(days, '--verdigris', days.find(day => String(day.day) === String(best.day)))
};

const worstDay = ({ bestDay: best, worstDay: worst, days, seconds, deaths }: LeagueStory): StoryCard | false => !!worst && String(worst.day) !== String(best?.day) && {
    id: 'worst-day', tone: '--vermilion', lead: 'The day to forget was', figure: formatDay(worst.day),
    text: sentences(`${happened(worst)}.`, `At your usual pace it would have been ${formatAmount(Math.max(0.1, deaths / seconds * worst.seconds))}.`),
    picture: drawDays(days, '--vermilion', days.find(day => String(day.day) === String(worst.day)))
};

const climb = (character: Climb): StoryCard => ({
    id: `climb-${character.name}`, tone: '--kind-campaign', lead: `${character.name} climbed to`, figure: `Level ${character.level}`,
    text: character.slowestSeconds > 0
        ? sentences(
            `The hardest step was level ${character.slowestLevel}: ${formatDuration(character.slowestSeconds)} for one level.`,
            character.asLongAsLevel > 2 && `In that same time ${character.name} once went from the beginning to level ${character.asLongAsLevel}.`)
        : `The almanac saw ${plural(character.curve.length, 'level')} of the way.`,
    picture: drawStairs(character.curve, character.slowestLevel, '--kind-campaign')
});

const richest = ({ richest: count }: LeagueStory, money: Money): StoryCard | false => !!count && {
    id: 'richest', tone: '--brass', lead: 'At your richest you held', figure: money.format(count.divine),
    text: sentences(
        `That was ${formatDay(count.at)}. ${count.topItem} made up ${share(count.topDivine, count.divine || 1)} of it.`,
        count.mirrorDivine > 0 && (count.divine >= count.mirrorDivine ? `It would have bought ${formatAmount(count.divine / count.mirrorDivine)} Mirrors of Kalandra.` : `A Mirror of Kalandra cost ${formatAmount(count.mirrorDivine / count.divine)} times as much that day.`)),
    picture: drawLine(count.worth, '--brass', 'highest')
};

const sale = ({ sale: best }: LeagueStory, money: Money): StoryCard | false => !!best && {
    id: 'sale', tone: '--verdigris', lead: `Somebody bought ${best.item} for`, figure: money.format(best.divine),
    text: sentences(
        best.seconds < 60 ? 'It sold within a minute.' : `It took ${formatLong(best.seconds)} to sell.`,
        best.askedDivine > best.divine * 1.01 ? `You first asked ${money.format(best.askedDivine)}.` : 'You got the price you first asked.',
        `Of all that your ${formatWhole(best.sold)} sales brought, ${share(best.divine, best.allDivine)} came from this one.`),
    picture: drawLengths([best.divine, best.allDivine - best.divine], '--verdigris')
};

const craft = ({ craft: dearest }: LeagueStory, money: Money): StoryCard | false => !!dearest && {
    id: 'craft', tone: '--kind-endgame', lead: `You wanted “${dearest.goal}”. It cost`, figure: money.format(dearest.spentDivine),
    text: sentences(
        dearest.topItem !== '' && `${dearest.topItem} alone took ${money.format(dearest.topDivine)}.`,
        !dearest.finished && 'It is not finished yet.',
        dearest.finished && dearest.resultDivine > 0 && `You said the result was worth ${money.format(dearest.resultDivine)}, ${dearest.resultDivine >= dearest.spentDivine ? 'so it paid for itself.' : 'less than you put in.'}`,
        dearest.crafts > 1 && `None of your other ${plural(dearest.crafts - 1, 'craft')} cost more.`),
    picture: dearest.resultDivine > 0 ? drawLengths([dearest.spentDivine, dearest.resultDivine], '--kind-endgame') : undefined
};

const meanwhile = (id: string, name: string, tone: Tone, price: PriceMeanwhile | undefined, format: (price: number) => string): StoryCard | false => {
    if (!price) return false;
    const [from, to] = [price.prices[0], price.prices[price.prices.length - 1]];
    const change = to / from - 1;
    const still = Math.abs(change) < 0.02;
    return {
        id, tone, lead: still ? `Meanwhile, ${name} stayed at` : `Meanwhile, ${name} ${change > 0 ? 'rose' : 'fell'} by`, figure: still ? format(to) : formatPercent(Math.abs(change)).replace('+', ''),
        text: `${format(from)} on ${formatDay(price.from)}, ${format(to)} on ${formatDay(price.to)}. In between it was as low as ${format(Math.min(...price.prices))} and as high as ${format(Math.max(...price.prices))}.`,
        picture: drawLine(price.prices, tone, 'last')
    };
};

const summary = (story: LeagueStory, money: Money): StoryCard => ({
    id: 'summary', tone: '--verdigris', lead: 'All of it, on one page:', figure: story.id || 'Your league', text: `${formatDay(story.from)} to ${formatDay(story.to)}.`,
    rows: ([
        ['Time played', formatHours(story.seconds)],
        ['Sessions', formatWhole(story.sessions)],
        story.maps > 0 && ['Maps', formatWhole(story.maps)],
        ['Deaths', formatWhole(story.deaths)],
        story.climbs.length > 0 && ['Highest level', formatWhole(Math.max(...story.climbs.map(character => character.level)))],
        story.favourite && ['Most time in', story.favourite.name],
        story.deadliest && ['Most deaths in', story.deadliest.name],
        story.richest && ['Richest count', money.format(story.richest.divine)],
        story.sale && ['Best sale', money.format(story.sale.divine)]
    ] as ([string, string] | false | undefined)[]).filter(row => !!row)
});

/** The story told in order. What there is too little of is left out. */
export const tellStory = (story: LeagueStory, money: Money): StoryCard[] => {
    const cards = [
        played(story), beginning(story), clock(story), ...story.climbs.map(climb), favourite(story), maps(story), longest(story), bestDay(story), deadliest(story), worstDay(story),
        richest(story, money), sale(story, money), craft(story, money),
        meanwhile('divine', 'a Divine Orb', '--brass', story.divine, price => `${formatAmount(price)} ex`),
        meanwhile('mirror', 'a Mirror of Kalandra', '--kind-trial', story.mirror, money.format)
    ].filter(card => card !== false);
    return cards.length < 2 ? cards : [...cards, summary(story, money)];
};

/** The same card without any of the names, also where the player wrote one in the goal of a craft. */
export const withoutNames = (card: StoryCard, names: string[]): StoryCard => {
    const wanted = names.filter(name => name !== '').sort((a, b) => b.length - a.length).map(name => name.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'));
    if (wanted.length === 0) return card;
    const pattern = new RegExp(`(?<![\\p{L}\\p{N}_])(?:${wanted.join('|')})(?![\\p{L}\\p{N}_])`, 'giu');
    const hide = (text: string) => text.replace(pattern, (_, offset: number) => offset === 0 ? 'My character' : 'my character');
    return { ...card, lead: hide(card.lead), figure: hide(card.figure), text: hide(card.text), rows: card.rows?.map(([label, value]) => [label, hide(value)]) };
};

export const mentionsName = (card: StoryCard, names: string[]) => {
    const hidden = withoutNames(card, names);
    return hidden.lead !== card.lead || hidden.figure !== card.figure || hidden.text !== card.text || !!card.rows?.some(([, value], index) => value !== hidden.rows![index][1]);
};
