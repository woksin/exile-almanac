/** The tier in wedges, the way Babylonian scribes wrote numbers: a chevron for ten, a wedge for one. */
export const TierMark = ({ tier }: { tier: number }) => {
    const tens = Math.floor(tier / 10);
    const ones = tier % 10;
    const left = tens * 15 + (tens > 0 && ones > 0 ? 3 : 0);
    const columns = Math.min(ones, 3);
    const rows = Math.ceil(ones / 3);
    const width = left + columns * 11;
    if (tier < 1 || tier > 99) return null;
    return (
        <svg className='tier-mark' viewBox={`0 0 ${width} 36`} width={width} height='36' aria-hidden='true'>
            {Array.from({ length: tens }, (_, index) => <path key={`ten-${index}`} d={`M${index * 15 + 13} 5 L${index * 15 + 1} 18 L${index * 15 + 13} 31 L${index * 15 + 8} 18 Z`} />)}
            {Array.from({ length: ones }, (_, index) => {
                const height = 36 / rows;
                const x = left + (index % 3) * 11;
                const y = Math.floor(index / 3) * height;
                return <path key={`one-${index}`} d={`M${x} ${y + 1} H${x + 10} L${x + 6} ${y + 5} V${y + height - 1.5} H${x + 4} V${y + 5} Z`} />;
            })}
        </svg>
    );
};
