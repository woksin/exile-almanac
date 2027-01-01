export interface NavigationGroup { title: string; items: { path: string; label: string }[] }

export const navigation: NavigationGroup[] = [
    { title: 'Play', items: [
        { path: '/', label: 'Today' },
        { path: '/plan', label: 'Session plan' },
        { path: '/sessions', label: 'Sessions' },
        { path: '/characters', label: 'Characters' },
        { path: '/campaign', label: 'Campaign' },
        { path: '/rewards', label: 'Permanent rewards' },
        { path: '/levelling', label: 'Levelling guide' },
        { path: '/builds', label: 'Builds' },
        { path: '/follow', label: 'Follow a build' },
        { path: '/maps', label: 'Maps' },
        { path: '/bosses', label: 'Boss fights' },
        { path: '/drops', label: 'Drops' },
        { path: '/waystones', label: 'Waystones' },
        { path: '/deaths', label: 'Deaths' }
    ] },
    { title: 'Economy', items: [
        { path: '/prices', label: 'Prices' },
        { path: '/exchange', label: 'Exchange' },
        { path: '/worth', label: 'Worth' },
        { path: '/hours', label: 'What your hours brought' },
        { path: '/sales', label: 'Sales' },
        { path: '/goals', label: 'Saving up' },
        { path: '/guess', label: 'Guess the price' }
    ] },
    { title: 'Items', items: [
        { path: '/items', label: 'Notebook' },
        { path: '/gear', label: 'Gear' },
        { path: '/gear/mix', label: 'Mix your gear' },
        { path: '/wanted', label: 'Wanted' }
    ] },
    { title: 'Workbench', items: [
        { path: '/crafts', label: 'Crafts' },
        { path: '/modifiers', label: 'Modifiers' },
        { path: '/chances', label: 'Chances' },
        { path: '/searches', label: 'Searches' },
        { path: '/filter', label: 'Loot filter' }
    ] },
    { title: 'Over time', items: [
        { path: '/look-back', label: 'Look back' },
        { path: '/league', label: 'Your league' },
        { path: '/then-and-now', label: 'Then and now' },
        { path: '/capsules', label: 'Time capsules' },
        { path: '/weeks', label: 'Weeks' },
        { path: '/hindsight', label: 'Hindsight' },
        { path: '/explorer', label: 'Explorer' },
        { path: '/ask', label: 'Ask your almanac' }
    ] },
    { title: 'Setup', items: [
        { path: '/log', label: 'Game log' },
        { path: '/now', label: 'Second screen' },
        { path: '/keeping', label: 'Keeping' },
        { path: '/pages', label: 'All pages' }
    ] }
];
