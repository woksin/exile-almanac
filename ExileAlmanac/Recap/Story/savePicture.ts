import type { StoryCard } from './cards';
import { pictureHeight, pictureWidth, type Tone } from './pictures';

const width = 1080;
const height = 1350;
const margin = 90;
const room = width - margin * 2;
const display = '"IM Fell English"';
const text = '"Alegreya Sans"';

const wrap = (context: CanvasRenderingContext2D, words: string) => {
    const lines: string[] = [];
    for (const word of words.split(/\s+/)) {
        const longer = lines.length > 0 ? `${lines[lines.length - 1]} ${word}` : word;
        if (lines.length > 0 && context.measureText(longer).width <= room) lines[lines.length - 1] = longer;
        else lines.push(word);
    }
    return lines;
};

/** Writes text as large as fits, and returns where the next thing can begin. */
const write = (context: CanvasRenderingContext2D, words: string, family: string, sizes: { from: number; to: number; lines: number }, top: number) => {
    let size = sizes.from;
    let lines: string[];
    do {
        context.font = `400 ${size}px ${family}`;
        lines = wrap(context, words);
        size -= 4;
    } while (size >= sizes.to && (lines.length > sizes.lines || lines.some(line => context.measureText(line).width > room)));
    const used = size + 4;
    const step = used * (family === display ? 1.04 : 1.36);
    // What cannot shrink any further is squeezed into the width rather than cut off.
    lines.forEach((line, index) => context.fillText(line, margin, top + used * 0.86 + index * step, room));
    return top + lines.length * step;
};

const paint = (canvas: HTMLCanvasElement, card: StoryCard) => {
    const context = canvas.getContext('2d')!;
    const styles = getComputedStyle(document.documentElement);
    const color = (tone: Tone) => styles.getPropertyValue(tone).trim();

    context.fillStyle = color('--ink-0');
    context.fillRect(0, 0, width, height);
    context.globalAlpha = 0.13;
    context.fillStyle = color(card.tone);
    context.fillRect(0, 0, width, height);
    context.globalAlpha = 1;

    context.fillStyle = color('--chalk');
    let top = write(context, card.lead, text, { from: 50, to: 34, lines: 4 }, margin);
    context.fillStyle = color(card.tone);
    top = write(context, card.figure, display, { from: 210, to: 72, lines: 3 }, top + 14);
    context.fillStyle = color('--chalk');
    top = write(context, card.text, text, { from: 42, to: 30, lines: 6 }, top + 34);

    const bottom = height - margin - 70;
    if (card.rows) {
        const step = Math.min(78, (bottom - top - 30) / card.rows.length);
        card.rows.forEach(([label, value], index) => {
            const line = top + 30 + (index + 0.7) * step;
            context.font = `400 38px ${text}`;
            context.fillStyle = color('--chalk-2');
            context.fillText(label, margin, line);
            const left = room - context.measureText(label).width - 40;
            context.font = `400 46px ${display}`;
            context.fillStyle = color('--chalk');
            context.textAlign = 'right';
            context.fillText(value, width - margin, line, left);
            context.textAlign = 'left';
        });
    }
    if (card.picture) {
        const scale = Math.min(room / pictureWidth, (bottom - top - 50) / pictureHeight);
        context.save();
        context.translate(margin, bottom - pictureHeight * scale);
        context.scale(scale, scale);
        context.lineCap = 'round';
        context.lineJoin = 'round';
        for (const shape of card.picture.shapes) {
            const path = new Path2D(shape.d);
            if (shape.stroke) {
                context.lineWidth = shape.stroke;
                context.strokeStyle = color(shape.tone);
                context.stroke(path);
            } else {
                context.fillStyle = color(shape.tone);
                context.fill(path);
            }
        }
        context.font = `400 22px ${text}`;
        context.textAlign = 'center';
        context.fillStyle = color('--chalk-2');
        card.picture.labels?.forEach(label => context.fillText(label.text, label.x, label.y));
        context.restore();
    }

    context.font = `400 32px ${display}`;
    context.fillStyle = color('--chalk-2');
    context.fillText('Exile Almanac', margin, height - margin + 10);
};

/** Draws the card in this browser and hands it to the player as a file. It is sent nowhere. */
export const savePicture = async (card: StoryCard, name: string) => {
    const written = [card.lead, card.figure, card.text, ...card.rows?.flat() ?? [], 'Exile Almanac 0123456789'].join(' ');
    await Promise.all([display, text].map(family => document.fonts.load(`400 40px ${family}`, written)));
    await document.fonts.ready;

    const canvas = Object.assign(document.createElement('canvas'), { width, height });
    paint(canvas, card);
    const blob = await new Promise<Blob | null>(resolve => canvas.toBlob(resolve, 'image/png'));
    if (!blob) throw new Error('The browser did not make a picture.');

    const url = URL.createObjectURL(blob);
    Object.assign(document.createElement('a'), { href: url, download: `exile-almanac-${name}.png` }).click();
    setTimeout(() => URL.revokeObjectURL(url), 10000);
};
