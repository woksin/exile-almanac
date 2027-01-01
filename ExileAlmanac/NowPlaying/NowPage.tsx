import { useEffect } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { NextPassive } from '../Builds/Follow/NextPassive';
import { NoteHere } from '../Campaign/Levelling/NoteHere';
import { AreaKind } from '../Journal/Areas/AreaKind';
import { useMarket } from '../Market/useMarket';
import { PriceWatches } from '../Market/Watches/Listing/Listing';
import { PriceDirection } from '../Market/Watches/PriceDirection';
import { areaKinds, kindStyle } from '../Ui/areaKinds';
import { formatDateTime, formatWhole, plural } from '../Ui/format';
import { useNow } from '../Ui/useNow';
import { CurrentPlay, type SecondScreen } from './NowPlaying';

const shownWatches = 4;

const clock = (seconds: number) => {
    const whole = Math.max(0, Math.floor(seconds));
    const two = (value: number) => String(value).padStart(2, '0');
    const hours = Math.floor(whole / 3600);
    return hours > 0 ? `${hours}:${two(Math.floor(whole / 60) % 60)}:${two(whole % 60)}` : `${Math.floor(whole / 60)}:${two(whole % 60)}`;
};

const secondsBetween = (from: Date, to: Date | number) => (new Date(to).getTime() - new Date(from).getTime()) / 1000;

const Watches = () => {
    const { league, prices, money } = useMarket();
    const [watches] = PriceWatches.use();
    const rows = (watches.data ?? []).filter(watch => watch.league === league).slice(0, shownWatches);
    if (rows.length === 0) return null;
    return (
        <dl aria-label='Watched prices'>{rows.map(watch => {
            const price = prices.data?.find(line => line.id === watch.itemId);
            return (
                <div key={String(watch.id)}>
                    <dt>{watch.itemName}</dt>
                    <dd className={watch.reachedAt ? 'good' : undefined}>
                        {price ? money.format(price.divine) : 'No price'}
                        <small>{watch.reachedAt ? 'reached' : 'waiting for'} {watch.direction === PriceDirection.atMost ? 'at most' : 'at least'} {money.format(watch.divine)}</small>
                    </dd>
                </div>
            );
        })}</dl>
    );
};

const Playing = ({ play, now }: { play: SecondScreen; now: number }) => {
    const inArea = play.earlierSeconds + secondsBetween(play.enteredAt, play.ongoing ? now : play.lastSeenAt);
    const isMap = play.kind === AreaKind.map;
    const ahead = play.usualSeconds - inArea;
    return (
        <>
            <div style={kindStyle(play.kind)}>
                <p className='now-place'>{play.ongoing ? '' : `Last seen ${formatDateTime(play.lastSeenAt)} · `}{areaKinds[play.kind].label}{play.areaLevel > 0 && `, level ${play.areaLevel}`}</p>
                <h1>{play.areaName}</h1>
                <p className='now-time'>
                    <strong>{clock(inArea)}</strong>
                    {isMap && play.earlierRuns > 0 && <span>{ahead >= 0 ? `${clock(ahead)} left of your usual time` : `${clock(-ahead)} over your usual time`}</span>}
                    {isMap && play.earlierRuns === 0 && <span>your first time in this map</span>}
                </p>
            </div>
            {play.ongoing && play.openRewardsHere > 0 && <p className='quiet'><Link to='/rewards'>{plural(play.openRewardsHere, 'open permanent reward')} here</Link></p>}
            <dl aria-label='This session'>
                <div><dt>Session</dt><dd>{clock(secondsBetween(play.sessionStartedAt, play.ongoing ? now : play.lastSeenAt))}</dd></div>
                <div><dt>Maps</dt><dd>{formatWhole(play.maps)}</dd></div>
                <div><dt>Deaths</dt><dd className={play.deaths > 0 ? 'bad' : undefined}>{formatWhole(play.deaths)}</dd></div>
                {isMap && play.earlierRuns > 0 && <div><dt>Shortest here</dt><dd>{clock(play.shortestSeconds)}<small>usual {clock(play.usualSeconds)}, {plural(play.earlierRuns, 'earlier run')}</small></dd></div>}
            </dl>
        </>
    );
};

/** Large type for a second monitor, or a browser source in OBS with ?transparent=1. */
export const NowPage = () => {
    const [search] = useSearchParams();
    const [result] = CurrentPlay.use();
    const now = useNow(1000);
    const transparent = search.get('transparent') === '1';
    useEffect(() => { document.title = 'Now · Exile Almanac'; }, []);
    useEffect(() => {
        document.documentElement.classList.toggle('see-through', transparent);
        return () => document.documentElement.classList.remove('see-through');
    }, [transparent]);

    const play = result.data?.[0];
    return (
        <main className='now'>
            {result.hasExceptions && !transparent && <p role='alert'>This could not be loaded. Check that the almanac and Chronicle are both running, then reload the page.</p>}
            {!play && !result.hasExceptions && !result.isPerforming && !transparent && <div><h1>Nothing recorded yet</h1><p className='now-time'>Point the almanac at your game log first. Then this page follows you by itself.</p></div>}
            {play && <Playing play={play} now={now} />}
            {play?.ongoing && <NextPassive />}
            {play?.ongoing && !transparent && <NoteHere />}
            <Watches />
            {!transparent && <p className='now-back'><Link to='/'>Back to the almanac</Link></p>}
        </main>
    );
};
