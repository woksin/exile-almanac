export const GuideSetSelect = ({ kind, sets, paired, selected, pick }: {
    kind: string; sets: { title: string }[]; paired: number | undefined | null; selected: number | undefined; pick: (index: number | undefined) => void;
}) => <>
    {paired == null && <p className='quiet'>This stage names no {kind} set.</p>}
    {sets.length > 0 && <div className='field'>
        <label htmlFor={`guide-${kind}-set`}>Guide {kind} set</label>
        <select id={`guide-${kind}-set`} className='plain' style={{ maxWidth: '100%' }} value={selected ?? ''} onChange={event => pick(event.target.value === '' ? undefined : Number(event.target.value))}>
            {paired == null && <option value=''>No set for this stage</option>}
            {sets.map((set, index) => <option key={index} value={index}>{set.title}{index === paired ? ' (this stage)' : ''}</option>)}
        </select>
    </div>}
</>;
