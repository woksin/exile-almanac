import { useLastAnswer } from '../../Ui/useLastAnswer';
import { CostOfSteps } from './Costs/Costs';
import type { PlannedStep } from './Planning/Planning';

export interface PlanShape { baseDivine: number; stopDivine: number; steps: Pick<PlannedStep, 'perTry' | 'percent' | 'tries' | 'divineEach'>[] }

/** What a plan may cost. The base and the steps with a fixed number of tries are spent whatever happens; the rest depends on chance. */
export const usePlanCost = (plan: PlanShape | undefined, spentDivine: number) => {
    const steps = plan?.steps ?? [];
    const open = steps.filter(step => step.percent > 0);
    const fixed = steps.filter(step => step.percent <= 0).reduce((sum, step) => sum + step.tries * step.perTry * step.divineEach, 0);
    const [result] = CostOfSteps.when(plan !== undefined).use({
        fixedDivine: (plan?.baseDivine ?? 0) + fixed, limitDivine: plan?.stopDivine ?? 0, spentDivine,
        tryDivine: open.map(step => step.perTry * step.divineEach), percents: open.map(step => step.percent)
    });
    const latest = useLastAnswer(plan && result.data?.expectedDivine !== undefined ? result.data : undefined);
    return { cost: plan && !result.hasExceptions ? latest : undefined, failed: result.hasExceptions };
};
