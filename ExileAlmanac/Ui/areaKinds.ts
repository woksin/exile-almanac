import { AreaKind } from '../Journal/Areas/AreaKind';

export const areaKinds: Record<AreaKind, { label: string; color: string }> = {
    [AreaKind.unknown]: { label: 'Somewhere new', color: 'var(--kind-unknown)' },
    [AreaKind.campaign]: { label: 'Campaign', color: 'var(--kind-campaign)' },
    [AreaKind.town]: { label: 'Town', color: 'var(--kind-town)' },
    [AreaKind.hideout]: { label: 'Hideout', color: 'var(--kind-hideout)' },
    [AreaKind.map]: { label: 'Map', color: 'var(--kind-map)' },
    [AreaKind.trial]: { label: 'Trial', color: 'var(--kind-trial)' },
    [AreaKind.endgame]: { label: 'Endgame', color: 'var(--kind-endgame)' }
};

export const kindStyle = (kind: AreaKind) => ({ '--kind': areaKinds[kind].color }) as React.CSSProperties;
