/** A small line without axes, scaled to its own range. */
export const Spark = ({ values, width = 90, height = 22 }: { values: number[]; width?: number; height?: number }) => {
    if (values.length < 2) return null;
    const low = Math.min(...values);
    const range = Math.max(...values) - low || 1;
    const points = values.map((value, index) => `${((index / (values.length - 1)) * width).toFixed(1)},${(height - 2 - ((value - low) / range) * (height - 4)).toFixed(1)}`);
    return (
        <svg width={width} height={height} aria-hidden='true' style={{ display: 'block' }}>
            <polyline points={points.join(' ')} fill='none' strokeWidth={1.6} stroke={values[values.length - 1] >= values[0] ? 'var(--verdigris)' : 'var(--vermilion)'} />
        </svg>
    );
};
