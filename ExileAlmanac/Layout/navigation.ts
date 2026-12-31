export interface NavigationGroup { title: string; items: { path: string; label: string }[] }

export const navigation: NavigationGroup[] = [
    { title: 'Play', items: [
        { path: '/', label: 'Today' },
        { path: '/sessions', label: 'Sessions' },
        { path: '/characters', label: 'Characters' },
        { path: '/campaign', label: 'Campaign' },
        { path: '/maps', label: 'Maps' },
        { path: '/deaths', label: 'Deaths' }
    ] },
    { title: 'Economy', items: [
        { path: '/prices', label: 'Prices' },
        { path: '/worth', label: 'Worth' },
        { path: '/sales', label: 'Sales' }
    ] },
    { title: 'Workbench', items: [
        { path: '/crafts', label: 'Crafts' },
        { path: '/searches', label: 'Searches' },
        { path: '/filter', label: 'Loot filter' }
    ] },
    { title: 'Look back', items: [
        { path: '/league', label: 'Your league' },
        { path: '/capsules', label: 'Time capsules' },
        { path: '/weeks', label: 'Weeks' },
        { path: '/explorer', label: 'Explorer' }
    ] },
    { title: 'Setup', items: [
        { path: '/log', label: 'Game log' },
        { path: '/now', label: 'Second screen' },
        { path: '/keeping', label: 'Keeping' }
    ] }
];
