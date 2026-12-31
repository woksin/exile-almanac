import { formatAmount, formatWhole } from '../../Ui/format';
import type { PriceQuestion } from './Drawing/Drawing';
import { QuestionKind } from './QuestionKind';

export const isRight = (question: PriceQuestion, chosen: number) => question.timesOff[chosen] <= 1;

/** What the player can choose between, as text. */
export const choicesOf = ({ kind, first, second, edges }: PriceQuestion) => {
    if (kind === QuestionKind.worthMore) return [first.name, second.name];
    const shown = edges.map(formatWhole);
    return [`Fewer than ${shown[0]}`, ...shown.slice(1).map((to, index) => `${shown[index]} to ${to}`), `${shown[shown.length - 1]} or more`];
};

/** What the prices of the round say, in one sentence. */
export const answerOf = ({ kind, first, second }: PriceQuestion) => {
    if (kind === QuestionKind.howMany) return `One ${second.name} is worth about ${formatAmount(second.divine / first.divine)} of ${first.name}.`;
    const [dear, cheap] = first.divine > second.divine ? [first, second] : [second, first];
    return `${dear.name} is worth about ${formatAmount(dear.divine / cheap.divine)} times as much as ${cheap.name}.`;
};
