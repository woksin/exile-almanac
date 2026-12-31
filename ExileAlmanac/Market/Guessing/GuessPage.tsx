import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { Page } from '../../Ui/Page';
import { Notice } from '../../Ui/QueryView';
import { CurrentPriceSource } from '../Leagues/Leagues';
import { UnitPicker } from '../UnitPicker';
import { DrawPriceRound } from './Drawing/Drawing';
import { Judgements } from './Judgements';
import { Round } from './Round';

interface Draw { league: string; seed: number }

const newSeed = () => Math.floor(Math.random() * 2 ** 31);

export const GuessPage = () => {
    const [source] = CurrentPriceSource.use();
    const league = source.data?.league ?? '';
    const [draw, setDraw] = useState<Draw>();
    const [playing, setPlaying] = useState(false);
    const [result] = DrawPriceRound.when(draw !== undefined).use({ league: draw?.league ?? '', seed: draw?.seed ?? 0 });
    // The answer to the draw before this one stays until the new one arrives.
    const round = draw && result.data?.seed === draw.seed && result.data.league === draw.league ? result.data : undefined;

    const start = () => { setDraw({ league, seed: newSeed() }); setPlaying(true); };
    const stop = () => { setDraw(undefined); setPlaying(false); };

    const game = () => {
        if (!draw) {
            if (source.isPerforming && !league) return <p className='quiet' role='status'>Loading…</p>;
            return league
                ? <Button label='Start a round' onClick={start} />
                : <Notice title='No prices yet'>The almanac follows no league yet. Open <Link to='/prices'>Prices</Link> to see how far it has come, then come back.</Notice>;
        }
        if (result.hasExceptions) return <Notice title='The round could not be drawn' failed actions={<Button label='Try again' onClick={start} />}>Check that the almanac and Chronicle are both running.</Notice>;
        if (!round) return <p className='quiet' role='status'>Choosing questions…</p>;
        if (round.questions.length === 0) {
            return (
                <Notice title='Too few prices for a round' actions={<Button label='Try again' onClick={start} />}>
                    Questions are only asked about goods that trade often enough to have a fair price, and {draw.league} has too few of them so far. <Link to='/prices'>Prices</Link> shows what is known.
                </Notice>
            );
        }
        return <Round key={round.seed} round={round} onAgain={start} onStop={stop} onDone={() => setPlaying(false)} />;
    };

    return (
        <Page title='Guess the price' lead='Ten questions on what goods are worth, from the real prices on the currency exchange. They get closer as you go.' actions={<UnitPicker />}>
            {game()}
            {(!playing || round?.questions.length === 0) && <Judgements />}
        </Page>
    );
};
