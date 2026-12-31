import { formatDuration, plural } from '../../Ui/format';
import { EstimateBasis } from './Foreseeing/EstimateBasis';
import type { PlanOutlook, StepEstimate } from './Foreseeing/PlanOutlook';
import { PlanFit } from './Foreseeing/PlanFit';
import type { PlanProgress, StepProgress } from './Listing/Listing';
import { PlanStepKind } from './Planning/PlanStepKind';

export const stepTitle = ({ kind, target, name }: Pick<StepProgress, 'kind' | 'target' | 'name'>) =>
    kind === PlanStepKind.maps ? `Run ${plural(target, 'map')}${name ? ` with ${name}` : ''}`
        : kind === PlanStepKind.level ? `Reach level ${target}`
            : kind === PlanStepKind.area ? `Enter ${name}` : name;

const untimed = (outlook: PlanOutlook) => outlook.steps.filter(step => step.basis === EstimateBasis.noHistory || step.basis === EstimateBasis.cannotBeTimed).length;

/** The verdict in one sentence, and what it leaves out. */
export const verdict = (outlook: PlanOutlook, minutes: number) => {
    const apart = formatDuration(Math.abs(minutes * 60 - outlook.seconds));
    const left = untimed(outlook);
    const rest = left > 0 ? `That leaves out ${plural(left, 'step')} the almanac cannot time.` : '';
    switch (outlook.fit) {
        case PlanFit.fits: return { title: `This fits, with about ${apart} to spare.`, rest };
        case PlanFit.tight: return { title: 'This is about as much as fits.', rest };
        case PlanFit.tooMuch: return { title: `This is about ${apart} more than you have.`, rest };
    }
    return outlook.steps.some(step => step.basis === EstimateBasis.noHistory)
        ? { title: 'No history yet.', rest: 'The almanac cannot say whether this fits until it has seen you do something like it.' }
        : { title: 'Nothing here can be timed.', rest: 'You are the best judge of whether it fits.' };
};

const span = (low: number, high: number) => {
    const [from, to] = [Math.max(1, Math.round(low / 60)), Math.max(1, Math.round(high / 60))];
    return from === to ? `about ${from} min` : `${from} to ${to} min`;
};

const atMost = 4;

/** What an estimate rests on. */
export const basisWords = (estimate: StepEstimate, kind: PlanStepKind, ofStrategy: boolean) => {
    switch (estimate.basis) {
        case EstimateBasis.ownMaps: {
            const maps = estimate.maps!;
            const which = ofStrategy ? ' with this strategy' : '';
            const took = maps.maps === 1 ? `Your only map${which} so far took ${span(maps.lowSeconds, maps.highSeconds)}`
                : `Your last ${maps.maps} maps${which} ${maps.maps > atMost ? 'mostly ' : ''}took ${span(maps.lowSeconds, maps.highSeconds)}`;
            return `${took}, and ${formatDuration(maps.eachSeconds)} with the stop after it.${maps.maps <= atMost ? ' That is little to go by.' : ''}`;
        }
        case EstimateBasis.ownLevels: return `These levels took you about ${formatDuration(estimate.seconds)} before. They come along with the maps, not on top.`;
        case EstimateBasis.noHistory: return kind === PlanStepKind.maps ? `No history yet${ofStrategy ? ' with this strategy' : ''}.` : 'No history yet: none of your characters has gone through all of these levels on record.';
        case EstimateBasis.alreadyThere: return 'The character you played last is already there.';
    }
    return kind === PlanStepKind.area ? 'Ticked off when you enter it. How long it takes to get there is not something the log can tell.' : 'You tick this off yourself.';
};

const list = (names: string[]) => names.length < 2 ? names.join('') : `${names.slice(0, -1).join(', ')} and ${names[names.length - 1]}`;

const inside = (title: string) => title.charAt(0).toLowerCase() + title.slice(1);

/** Planned against done, in plain words. */
export const tellAfter = (plan: PlanProgress) => {
    if (plan.secondsPlayed === 0) return [`You had ${formatDuration(plan.minutes * 60)}. No play was recorded under this plan.`];
    const done = plan.steps.filter(step => step.doneAt).length;
    const open = plan.steps.filter(step => !step.doneAt);
    const usual = plan.outlook.steps.find((step, index) => step.maps && !plan.steps[index].name)?.maps ?? plan.outlook.steps.find(step => step.maps)?.maps;
    const now = plan.rhythm;
    // Under a minute apart is no difference worth explaining.
    const comparable = usual && usual.maps >= 3 && now.maps >= 3 && Math.abs(now.eachSeconds - usual.eachSeconds) >= 60;
    return [
        `You had ${formatDuration(plan.minutes * 60)} and played ${formatDuration(plan.secondsPlayed)}.`,
        open.length === 0 ? 'Everything on the plan got done.' : `${done === 0 ? 'None' : done} of ${plural(plan.steps.length, 'step')} got done.`,
        comparable && `A map with the stop after it took ${formatDuration(now.eachSeconds)}, against ${formatDuration(usual.eachSeconds)} before, so ${now.eachSeconds > usual.eachSeconds ? 'fewer' : 'more'} fitted in.`,
        (plan.levels > 0 || plan.deaths > 0) && `Along the way: ${list([plan.levels > 0 && plural(plan.levels, 'level'), plan.deaths > 0 && plural(plan.deaths, 'death')].filter(part => part !== false))}.`,
        open.length > 0 && `Still there for another day: ${list(open.map(step => step.kind === PlanStepKind.maps && step.done > 0 ? `${step.target - step.done} of the ${step.target} maps${step.name ? ` with ${step.name}` : ''}` : step.kind === PlanStepKind.own ? step.name : inside(stepTitle(step))))}.`
    ].filter(part => part !== false);
};
