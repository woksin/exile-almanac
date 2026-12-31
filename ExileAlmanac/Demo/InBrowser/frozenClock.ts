/**
 * Lets the clock of this page start at a given moment and run on from there. The captured play is as old as the day it
 * was captured, so with the real clock "today" would soon be empty and everything would be "last seen" months ago.
 * Must run before other modules load: some keep a reference to Date.
 */
export const startClockAt = (moment: number) => {
    const Real = Date;
    const behind = Real.now() - moment;
    const now = () => Real.now() - behind;
    const Frozen: DateConstructor = new Proxy(Real, {
        construct: (target, args: unknown[], newTarget) =>
            Reflect.construct(target, args.length ? args : [now()], newTarget === Frozen ? target : newTarget) as Date,
        apply: () => new Real(now()).toString(),
        get: (target, name) => name === 'now' ? now : Reflect.get(target, name) as unknown
    });
    Real.prototype.constructor = Frozen;
    globalThis.Date = Frozen;
};
