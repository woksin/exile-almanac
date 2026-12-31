import { lookAround, sayLookAround } from './asides';
import { answerTo } from './captured';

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
const refuse = () => reply({
    ...outcome, isSuccess: false, isValid: false, response: null, refusal: lookAround,
    validationResults: [{ severity: 3, message: lookAround, members: [], state: null }]
});

/** Answers what the pages ask the almanac's server, so that everything above fetch runs as it is. */
export const standInForServer = () => {
    const real = window.fetch.bind(window);
    window.fetch = async (input, init) => {
        const url = new URL(input instanceof Request ? input.url : input, document.baseURI);
        if (url.origin !== window.location.origin || !(url.pathname.startsWith(api) || url.pathname.startsWith('/.cratis'))) return real(input, init);
        if (!url.pathname.startsWith(api)) return reply({}, 404);
        if ((init?.method ?? 'GET') === 'GET') return query(url);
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
