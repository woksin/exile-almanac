import { TimeStanding } from './TimeStanding';

/** A time to the second, as 4:05 or 1:02:05: bests are often decided by seconds. */
export const formatClock = (seconds: number) => {
    const whole = Math.max(0, Math.round(seconds));
    const pad = (value: number) => String(value).padStart(2, '0');
    const hours = Math.floor(whole / 3600);
    const minutes = Math.floor(whole / 60) % 60;
    return hours > 0 ? `${hours}:${pad(minutes)}:${pad(whole % 60)}` : `${minutes}:${pad(whole % 60)}`;
};

/** A difference in time in words, so it does not rest on colour or a sign. */
export const formatChange = (seconds: number) => seconds === 0 ? 'same' : `${formatClock(Math.abs(seconds))} ${seconds > 0 ? 'slower' : 'faster'}`;

export const changeTone = (seconds: number) => seconds > 0 ? 'bad' : seconds < 0 ? 'good' : '';

/** What to say beside a time that is not simply counted. */
export const standingNote: Partial<Record<TimeStanding, string>> = {
    [TimeStanding.died]: 'died, not counted',
    [TimeStanding.leftAtOnce]: 'left within a minute, not counted',
    [TimeStanding.unfinished]: 'may not be over',
    [TimeStanding.leftOutByPlayer]: 'left out by you',
    [TimeStanding.countedByPlayer]: 'counted by you'
};

export const mayBeBest = (standing: TimeStanding) => standing === TimeStanding.counts || standing === TimeStanding.countedByPlayer;
