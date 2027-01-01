const site = 'pathofexile.com';

/** The saved address when it really is a trade search. A restored file is not checked by the command, so the page checks again. */
export const tradeLink = (link?: string | null) => {
    if (!link || !URL.canParse(link)) return undefined;
    const { protocol, hostname, pathname, username, href } = new URL(link);
    const ours = hostname === site || hostname.endsWith(`.${site}`);
    return protocol === 'https:' && ours && !username && pathname.startsWith('/trade2/') ? href : undefined;
};
