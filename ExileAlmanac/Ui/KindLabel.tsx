import type { AreaKind } from '../Journal/Areas/AreaKind';
import { areaKinds, kindStyle } from './areaKinds';

export const KindLabel = ({ kind, children }: { kind: AreaKind; children?: React.ReactNode }) => (
    <span className='kind' style={kindStyle(kind)} title={areaKinds[kind].label}>{children ?? areaKinds[kind].label}</span>
);
