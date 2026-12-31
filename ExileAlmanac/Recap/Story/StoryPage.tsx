import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { MyCharacters } from '../../Journal/Characters/Listing/Listing';
import { useMarket } from '../../Market/useMarket';
import { Page } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { mentionsName, type StoryCard, tellStory, withoutNames } from './cards';
import { pictureHeight, pictureWidth, type Picture } from './pictures';
import { savePicture } from './savePicture';
import { type LeagueStory, StoryOfLeague } from './Story';

// A query without a league is never sent; the server takes this one to mean the league used last.
const latest = 'latest';
const startKey = 'almanac.league-start';

const Drawing = ({ picture }: { picture: Picture }) => (
    <svg className='tale-picture' viewBox={`0 0 ${pictureWidth} ${pictureHeight}`} aria-hidden='true'>
        {picture.shapes.map((shape, index) => shape.stroke
            ? <path key={index} d={shape.d} fill='none' stroke={`var(${shape.tone})`} strokeWidth={shape.stroke} strokeLinecap='round' strokeLinejoin='round' />
            : <path key={index} d={shape.d} fill={`var(${shape.tone})`} />)}
        {picture.labels?.map(label => <text key={label.text} x={label.x} y={label.y} textAnchor='middle' fontSize={22} fill='var(--chalk-2)'>{label.text}</text>)}
    </svg>
);

const Card = ({ card, names, position }: { card: StoryCard; names: string[]; position: number }) => {
    const [showNames, setShowNames] = useState(false);
    const [message, setMessage] = useState('');
    const save = async () => {
        setMessage('');
        try {
            // The name of the file must not give away what the picture hides.
            await savePicture(showNames ? card : withoutNames(card, names), card.id.startsWith('climb-') ? `climb-${position}` : card.id);
            setMessage('Saved with your downloads.');
        } catch {
            setMessage('The picture could not be made. Try again, or use another browser.');
        }
    };
    const size = card.figure.length > 16 ? 'tale long' : 'tale';
    return (
        <li className={size} style={{ '--tone': `var(${card.tone})` } as React.CSSProperties}>
            <article aria-labelledby={`tale-${position}`}>
                <div className='tale-words'>
                    <h2 id={`tale-${position}`}><span className='tale-lead'>{card.lead} </span><span className='tale-figure'>{card.figure}</span></h2>
                    <p className='tale-text'>{card.text}</p>
                </div>
                {card.picture && <Drawing picture={card.picture} />}
                {card.rows && <dl className='tale-rows'>{card.rows.map(([label, value]) => <div key={label}><dt>{label}</dt><dd>{value}</dd></div>)}</dl>}
                <div className='tale-save'>
                    <Button label='Save as picture' aria-label={`Save as picture: ${card.lead} ${card.figure}`} onClick={() => void save()} />
                    {mentionsName(card, names) && <label><input type='checkbox' checked={showNames} onChange={event => setShowNames(event.target.checked)} /> Show the character’s name in the picture</label>}
                    <span role='status' className='quiet'>{message}</span>
                </div>
            </article>
        </li>
    );
};

const Tale = ({ story, names }: { story: LeagueStory; names: string[] }) => {
    const { money } = useMarket();
    const cards = useMemo(() => tellStory(story, money), [story, money]);
    const everyone = useMemo(() => [...new Set([...names, ...story.climbs.map(character => character.name)])], [names, story]);
    return cards.length === 0
        ? <Notice title='The story has only just begun'>Play for an hour or so, and the first card appears here.</Notice>
        : <ol className='tales'>{cards.map((card, index) => <Card key={card.id} card={card} names={everyone} position={index + 1} />)}</ol>;
};

export const StoryPage = () => {
    const { league } = useMarket();
    const [start, setStart] = useState(() => localStorage.getItem(startKey) ?? '');
    const from = new Date(`${start}T00:00`).getTime();
    const [story] = StoryOfLeague.use({ league: league || latest, since: Number.isFinite(from) ? Math.max(0, from / 1000) : 0 });
    const [characters] = MyCharacters.use();
    const names = useMemo(() => characters.data?.length > 0 ? characters.data.map(character => character.id) : [], [characters.data]);
    const choose = (value: string) => { localStorage.setItem(startKey, value); setStart(value); };
    return (
        <Page title='Your league' lead='What the almanac remembers of it. Every card can be saved as a picture; that happens in this browser and is sent nowhere.' actions={
            <div className='field'>
                <label htmlFor='story-start'>Count from</label>
                <input id='story-start' className='plain' type='date' value={start} onChange={event => choose(event.target.value)} aria-describedby='story-start-help' />
                <small id='story-start-help' className='quiet'>The game log does not say when a league began. Empty counts everything.</small>
            </div>}>
            <QueryView result={story} empty={start
                ? <Notice title='Nothing was played since that day'>Choose an earlier day, or empty the field to count everything.</Notice>
                : <Notice title='There is no story yet'>Choose your game log on the <Link to='/log'>Game log</Link> page, and say which characters are yours.</Notice>}>
                {([told]) => <Tale story={told} names={names} />}
            </QueryView>
        </Page>
    );
};
