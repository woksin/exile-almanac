import { CurrentPriceSource } from './Leagues/Leagues';
import { PricesInLeague } from './Prices/Listing/Listing';
import { moneyFrom, useUnit } from './units';

/** The followed league with its prices and a way to show them. */
export const useMarket = () => {
    const [source] = CurrentPriceSource.use();
    const league = source.data?.league ?? '';
    const [prices] = PricesInLeague.use({ league });
    const [unit] = useUnit();
    // Until the first answer arrives the query holds an empty object, whatever its type says.
    return { source: source.data?.leagues ? source.data : undefined, league, prices, money: moneyFrom(prices.data, unit) };
};
