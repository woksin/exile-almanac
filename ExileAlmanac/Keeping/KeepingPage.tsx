import { Link } from 'react-router-dom';
import { Page, Section } from '../Ui/Page';

export const KeepingPage = () => (
    <Page title='Keeping' lead='Your history belongs to you. Here is where it lives, and how to take a copy with you.'>
        <Section title='Take a copy'>
            <p style={{ maxWidth: '65ch' }}>One file with every event the almanac has recorded, in the order it was recorded: sessions, areas, levels, deaths, prices, counts, sales, crafts, notes and time capsules.</p>
            <p style={{ margin: '1rem 0' }}><a href='/api/keeping/export' download>Download everything</a></p>
            <ul className='facts quiet' style={{ maxWidth: '65ch' }}>
                <li>It holds the names of the characters you said are yours, and what you wrote in capsules that are still sealed. Think of that before you give it to anybody.</li>
                <li>It is plain text in the JSON Lines format: one JSON object per line. The first line names the format and its version. The last line says how many events there are; if it is missing, the download was cut short.</li>
                <li>The almanac cannot read this file back in yet. It is a copy to keep, or to use in your own tools.</li>
            </ul>
        </Section>
        <div className='columns'>
            <Section title='Where it lives'>
                <ul className='facts' style={{ maxWidth: '65ch' }}>
                    <li>Everything is stored on this machine, in Chronicle, the event store the almanac runs beside itself.</li>
                    <li>If you started the almanac as the README describes, that is a Docker volume with a name that ends in <code>chronicle-data</code>. You can find it with <code>docker volume ls</code>. Removing that volume removes your history.</li>
                    <li>A few settings stay in this browser only: the currency prices are shown in, the prices in your loot filter, and the day your league story counts from. They are not in the file.</li>
                    <li>Your game log is only read, never changed or moved. You choose it on the <Link to='/log'>Game log</Link> page.</li>
                </ul>
            </Section>
            <Section title='What leaves this machine'>
                <ul className='facts' style={{ maxWidth: '65ch' }}>
                    <li>The almanac asks Grinding Gear Games’ public server for the prices of each finished hour. That request says nothing about you or your play.</li>
                    <li>Nothing else is sent. There is no account, and other machines cannot open these pages unless you change where the almanac listens.</li>
                </ul>
            </Section>
        </div>
    </Page>
);
