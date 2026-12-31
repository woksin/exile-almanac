import { Link } from 'react-router-dom';
import { Page, Section } from '../Ui/Page';

export const AskPage = () => (
    <Page title='Ask your almanac' lead='Ask about your own play and check the answer against your records.'>
        <Section title='Assistant connection is off'>
            <p>There is no assistant endpoint or token yet. The almanac cannot securely verify who is asking to connect.</p>
            <p>Claude Desktop, ChatGPT Desktop, VS Code and pi cannot connect to this installation.</p>
        </Section>
        <Section title='Share a debrief yourself'>
            <p>Open a recorded session or week. Choose Copy as Markdown or Download .md, review the note, then share only what you want your assistant to see. Ask it to cite the links in the note.</p>
            <p>Your assistant can read what you share. It cannot read other records, open links on your machine from a cloud service, or change anything in the almanac. Your assistant provider may keep what you send.</p>
            <div className='page-actions'><Link to='/sessions'>Open Sessions</Link><Link to='/weeks'>Open Weeks</Link></div>
        </Section>
        <Section title='Questions to try'>
            <ul className='facts'>
                <li>What stood out this week compared with my earlier weeks?</li>
                <li>Which maps took less time than usual, and what did the log actually measure?</li>
                <li>What moved in price while I played, and which parts of the note support that?</li>
            </ul>
        </Section>
    </Page>
);
