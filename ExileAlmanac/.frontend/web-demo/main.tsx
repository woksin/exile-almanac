import { startMemory } from '../../Demo/InBrowser/browserMemory';
import { startClockAt } from '../../Demo/InBrowser/frozenClock';
import { standInForServer } from '../../Demo/InBrowser/standIn';
import captured from '../../../demo/web/captured.json';

startClockAt(captured.at);
startMemory(captured.at, captured.awaySince);
standInForServer();

// GitHub Pages has no page at /demo/sessions, so its 404 page sends the way here.
const wanted = new URLSearchParams(window.location.search).get('page');
if (wanted !== null) window.history.replaceState(null, '', import.meta.env.BASE_URL + wanted.replace(/^\/+/, ''));

// Loaded only now: the app keeps references to Date and reads this browser's memory as it loads.
void import('./start');
