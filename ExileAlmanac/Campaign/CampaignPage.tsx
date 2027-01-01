import { Link } from 'react-router-dom';
import { Page, Section } from '../Ui/Page';
import { Notice, QueryView } from '../Ui/QueryView';
import { ActRace } from './ActRace';
import { CampaignRuns } from './Listing/Listing';
import { RewardComparison } from './Rewards/Checking/RewardComparison';
import { SplitSection } from './SplitSection';

export const CampaignPage = () => {
    const [runs] = CampaignRuns.use();
    return (
        <Page title='Campaign' lead='Compare how long each act and area took, and check your permanent rewards.'>
            <QueryView result={runs} empty={<Notice title='No campaign yet' actions={<Link to='/log'>Choose your characters</Link>}>Acts appear once a character of yours has played the campaign in the log you gave the almanac.</Notice>}>
                {all => (
                    <>
                        <Section title='Act by act' note='Time played up to the first map, towns included.'><ActRace runs={all} /></Section>
                        <SplitSection />
                    </>
                )}
            </QueryView>
            <RewardComparison />
        </Page>
    );
};
