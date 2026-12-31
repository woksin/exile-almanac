const dateTime = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' });
const date = new Intl.DateTimeFormat('en-GB', { weekday: 'short', day: 'numeric', month: 'short' });
const longDate = new Intl.DateTimeFormat('en-GB', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
const time = new Intl.DateTimeFormat('en-GB', { hour: '2-digit', minute: '2-digit' });
const whole = new Intl.NumberFormat('en-GB', { maximumFractionDigits: 0 });

export const formatDateTime = (value: Date) => dateTime.format(new Date(value));
export const formatDate = (value: Date) => date.format(new Date(value));
export const formatLongDate = (value: Date) => longDate.format(new Date(value));
export const formatTime = (value: Date) => time.format(new Date(value));
export const formatWhole = (value: number) => whole.format(value);

/** Two or three significant digits, so a price of 0.0123 and one of 1234 are both readable. */
export const formatAmount = (value: number) => {
    const size = Math.abs(value);
    if (size === 0) return '0';
    if (size >= 100) return whole.format(value);
    return new Intl.NumberFormat('en-GB', { maximumSignificantDigits: size >= 10 ? 3 : 2 }).format(value);
};

export const formatPercent = (ratio: number) => `${ratio > 0 ? '+' : ratio < 0 ? '−' : ''}${formatAmount(Math.abs(ratio * 100))}%`;

export const formatDuration = (seconds: number) => {
    if (seconds < 60) return `${Math.max(0, Math.round(seconds))} s`;
    const minutes = Math.floor(seconds / 60);
    if (minutes < 60) return `${minutes} min`;
    const rest = minutes % 60;
    return rest === 0 ? `${Math.floor(minutes / 60)} h` : `${Math.floor(minutes / 60)} h ${rest} min`;
};

export const plural = (count: number, one: string, many = `${one}s`) => `${whole.format(count)} ${count === 1 ? one : many}`;

/** A chance from 0 to 1, never rounded to certain or impossible when it is neither. */
export const formatChance = (chance: number) => {
    if (chance <= 0) return '0%';
    if (chance > 1 - 1e-9) return '100%';
    if (chance > 0.999) return 'over 99.9%';
    if (chance < 0.0001) return 'under 0.01%';
    return `${formatAmount(chance * 100)}%`;
};
