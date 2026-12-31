import { Link } from 'react-router-dom';
import { Page } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { BossSection } from './BossSection';
import { AllBossFights } from './Fights/Fights';

export const BossesPage = () => {
    const [fights] = AllBossFights.use();
    return (
        <Page title='Boss fights' lead='Your tries in areas made for a boss. The game log says when you went in and when you died, but never who won, so you mark the wins.'>
            <QueryView result={fights} empty={
                <Notice title='No boss fights yet' actions={<Link to='/log'>Check the game log</Link>}>
                    When you enter a boss arena, the try shows up here on its own. Citadels and bosses in ordinary maps are on the Maps page.
                </Notice>}>
                {rows => (
                    <>
                        <p className='quiet' style={{ maxWidth: '75ch' }}>One try is one arena, however many times you went back into it. Citadels count as maps, so they are on the <Link to='/maps'>Maps page</Link>.</p>
                        {rows.map(fight => <BossSection key={fight.id} fight={fight} />)}
                    </>
                )}
            </QueryView>
        </Page>
    );
};
