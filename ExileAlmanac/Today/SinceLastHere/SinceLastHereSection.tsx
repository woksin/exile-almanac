import { Button } from '@cratis/components/Common';
import { Link } from 'react-router-dom';
import { useMarket } from '../../Market/useMarket';
import type { Money } from '../../Market/units';
import { formatDateTime, formatDuration, plural } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { useLastHere } from './lastHere';
import { BriefingKind } from './BriefingKind';
import { SinceLastHere, type BriefingLine } from './SinceLastHere';

const time = (seconds: number) => `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`;

const describe = (line: BriefingLine, money: Money): { to: string; text: string } => {
    switch (line.kind) {
        case BriefingKind.watchReached:
            return { to: `/prices/${line.targetId}`, text: `${line.name} reached your price: ${money.format(line.divine)}, you watched for ${money.format(line.before)}.` };
        case BriefingKind.capsuleReady:
            return { to: '/capsules', text: line.count === 1 ? 'A time capsule is ready to open.' : `${line.count} time capsules are ready to open.` };
        case BriefingKind.fastestTime:
            return { to: '/maps', text: `New fastest time in ${line.name}: ${time(line.seconds)}, before it was ${time(line.before)}.` };
        case BriefingKind.played: {
            const parts = [
                `${formatDuration(line.seconds)} played`,
                line.maps > 0 && plural(line.maps, 'map'),
                line.levels > 0 && `${plural(line.levels, 'level')} gained`,
                line.deaths > 0 && plural(line.deaths, 'death')
            ].filter(Boolean);
            return { to: line.targetId ? `/sessions/${line.targetId}` : '/sessions', text: `${plural(line.count, 'session')}: ${parts.join(', ')}.` };
        }
        case BriefingKind.priceMoved:
            return {
                to: `/prices/${line.targetId}`,
                text: `${line.name} went from ${money.format(line.before)} to ${money.format(line.after)} each. ${line.count === 1 ? 'Yours is' : `Your ${line.count} are`} worth ${money.format(Math.abs(line.divine))} ${line.divine > 0 ? 'more' : 'less'}.`
            };
        case BriefingKind.worth:
            return { to: '/worth', text: `Your last count is worth ${money.format(line.divine)} at today’s prices. At the prices back then it was ${money.format(line.before)}.` };
        case BriefingKind.waitingSales:
            return {
                to: '/sales',
                text: line.count === 1
                    ? `${line.name} has been for sale longer than your usual ${formatDuration(line.seconds)} to sell.`
                    : `${line.count} offers have waited longer than your usual ${formatDuration(line.seconds)} to sell. ${line.name} has waited longest.`
            };
        default:
            return {
                to: '/crafts',
                text: line.count === 1 ? `Your craft “${line.name}” is still open.` : `${line.count} crafts are still open, the newest is “${line.name}”.`
            };
    }
};

const Briefing = ({ since, dismiss }: { since: number; dismiss: () => void }) => {
    const { league, money } = useMarket();
    const [lines] = SinceLastHere.use({ since, league });
    // Nothing to say shows nothing at all. Until the league is known the answer would be half of one.
    if (!league || !(lines.data?.length > 0)) return null;
    return (
        <Section title='Since you were last here' note={`Since ${formatDateTime(new Date(since))}, when this browser last showed the almanac.`}>
            <ul className='plain-list facts'>
                {lines.data.map(line => {
                    const { to, text } = describe(line, money);
                    return <li key={line.id}><Link to={to}>{text}</Link></li>;
                })}
            </ul>
            <Button type='button' text label='Dismiss' aria-label='Dismiss the briefing' onClick={dismiss} />
        </Section>
    );
};

export const SinceLastHereSection = () => {
    const { since, dismiss } = useLastHere();
    return since === undefined ? null : <Briefing since={since} dismiss={dismiss} />;
};
