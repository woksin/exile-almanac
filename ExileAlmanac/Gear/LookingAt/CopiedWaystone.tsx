import { CheckWaystones } from '../../Atlas/Waystones/Checking/Checking';
import { AllWaystoneRules } from '../../Atlas/Waystones/Listing/Listing';
import { StoneCard } from '../../Atlas/Waystones/StoneCard';
import { TollOfModifiers } from '../../Atlas/Waystones/Toll/Toll';
import { useCopyAnswer } from './useCopyAnswer';

const checkWaystones = () => new CheckWaystones();

export const CopiedWaystone = ({ text }: { text: string }) => {
    const [rules] = AllWaystoneRules.use();
    const [tolls] = TollOfModifiers.use();
    const result = useCopyAnswer(checkWaystones, text, rules.data);
    const stone = result?.answer?.stones[0];
    if (!result) return <p role='status' className='quiet'>Checking your waystone rules…</p>;
    if (!stone) return <p role='alert' className='bad'>{result.message || 'No waystone could be read from this copy.'}</p>;
    return (
        <ol className='stones'>
            <StoneCard stone={stone} tolls={tolls.data ?? []} of={1} openLabel='Record this waystone as opened' hasRules={!!rules.data?.length} />
        </ol>
    );
};
