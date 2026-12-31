/** The whole address of a page, for links that leave the app. The almanac may live below the root of a site. */
export const pageAddress = (path: string) => new URL(`${import.meta.env.BASE_URL}${path.replace(/^\//, '')}`, window.location.origin).href;
