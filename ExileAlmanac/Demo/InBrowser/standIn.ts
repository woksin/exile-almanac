import { lookAround, onlySamples, sayLookAround } from './asides';
import { answerTo, answerToCopy } from './captured';

const api = '/api/';
const noId = '00000000-0000-0000-0000-000000000000';

const outcome = {
    correlationId: noId, isSuccess: true, isAuthorized: true, isValid: true, hasExceptions: false,
    validationResults: [], exceptionMessages: [], exceptionStackTrace: '', authorizationFailureReason: ''
};

const reply = (body: object, status = 200) => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });

const query = async (url: URL) => {
    const parameters = new URLSearchParams([...url.searchParams].filter(([name]) => !name.startsWith('waitForFirstResult')));
    const { data, failed } = await answerTo(url.pathname.slice(api.length), parameters);
    return reply({ ...outcome, isReady: true, isSuccess: !failed, hasExceptions: failed, data, paging: { page: 0, size: 0, totalItems: 0, totalPages: 0 } });
};

/** Refuses in every shape the pages read a refusal from: a command's validation result, and the plain refusal of a file. */
const refuse = (why = lookAround) => reply({
    ...outcome, isSuccess: false, isValid: false, response: null, refusal: why,
    validationResults: [{ severity: 3, message: why, members: [], state: null }]
});

/** The commands that only read a copied item, whose answers were captured for the items in the demo. */
const readingCopies = ['gear/looking-at', 'gear/wanted/checking', 'atlas/waystones/checking', 'workbench/modifiers'];

const readCopy = async (route: string, body: string) => {
    const { text } = JSON.parse(body) as { text: string };
    const response = await answerToCopy(route, text);
    return response === undefined ? refuse(onlySamples) : reply({ ...outcome, response });
};

/** Answers what the pages ask the almanac's server, so that everything above fetch runs as it is. */
export const standInForServer = () => {
    const real = window.fetch.bind(window);
    window.fetch = async (input, init) => {
        const url = new URL(input instanceof Request ? input.url : input, document.baseURI);
        if (url.origin !== window.location.origin || !(url.pathname.startsWith(api) || url.pathname.startsWith('/.cratis'))) return real(input, init);
        if (!url.pathname.startsWith(api)) return reply({}, 404);
        if ((init?.method ?? 'GET') === 'GET') return query(url);
        const route = url.pathname.slice(api.length);
        if (readingCopies.includes(route) && typeof init?.body === 'string') return readCopy(route, init.body);
        // The import page reads its refusal as plain text.
        return url.pathname.endsWith('/import') ? new Response(lookAround, { status: 409 }) : refuse();
    };
    // Downloads are plain links to the server.
    document.addEventListener('click', event => {
        if (!(event.target instanceof Element) || !event.target.closest(`a[href^="${api}"]`)) return;
        event.preventDefault();
        sayLookAround();
    });
};
