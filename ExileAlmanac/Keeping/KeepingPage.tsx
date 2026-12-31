import { UnreadSection } from './Unread/UnreadSection';
import { Link } from 'react-router-dom';
import { Page, Section } from '../Ui/Page';
import { ReadExport } from './Restoring/ReadExport';

export const KeepingPage = () => (
    <Page title='Keeping' lead='Your history belongs to you. Here is where it lives, and how to take a copy with you.'>
        <Section title='Take a copy'>
            <p style={{ maxWidth: '65ch' }}>One file with every event the almanac has recorded, in the order it was recorded: sessions, areas, levels, deaths, prices, counts, sales, crafts, notes and time capsules.</p>
            <p style={{ margin: '1rem 0' }}><a href='/api/keeping/export' download>Download everything</a></p>
            <ul className='facts quiet' style={{ maxWidth: '65ch' }}>
                <li>It holds the names of the characters you said are yours, and what you wrote in capsules that are still sealed. Think of that before you give it to anybody.</li>
                <li>It is plain text in the JSON Lines format: one JSON object per line. The first line names the format and its version. The last line says how many events there are; if it is missing, the download was cut short.</li>
            </ul>
        </Section>
        <ReadExport />
        <UnreadSection />
        <div id='start-over' tabIndex={-1}>
            <Section title='Start over' note='Removing the data volume permanently deletes all recorded history.'>
                <p style={{ maxWidth: '65ch' }}>Chronicle does not let the almanac empty its active event store, so there is no erase button.</p>
                <p style={{ maxWidth: '65ch' }}><a href='/api/keeping/export' download>Download everything first</a> if you want to keep a copy. Removing the volume does not delete your game log or browser settings.</p>
                <p style={{ maxWidth: '65ch' }}><strong>Docker Compose:</strong> In the folder with <code>compose.yaml</code>, run <code>docker compose down -v</code> to delete the history, then <code>docker compose up -d</code> to start again.</p>
                <p><strong>From source:</strong></p>
                <ol className='facts' style={{ maxWidth: '65ch' }}>
                    <li>Stop the Aspire AppHost and its resources (Ctrl+C in the terminal that started it).</li>
                    <li>Run <code>docker volume ls</code>. Find this AppHost’s volume whose name ends in <code>chronicle-data</code>.</li>
                    <li>Run <code>docker volume rm &lt;name&gt;</code> with that exact name.</li>
                    <li>If Docker says the volume is in use, run <code>docker ps -a --filter volume=&lt;name&gt;</code>. Remove only the stopped Chronicle container listed there with <code>docker container rm &lt;id&gt;</code>, then retry removing the volume.</li>
                    <li>Start the AppHost again with <code>dotnet run --project ExileAlmanac.Composition</code>.</li>
                </ol>
            </Section>
        </div>
        <div className='columns'>
            <Section title='Where it lives'>
                <ul className='facts' style={{ maxWidth: '65ch' }}>
                    <li>Everything is stored on this machine, in Chronicle, the event store the almanac runs beside itself.</li>
                    <li>Both Docker Compose and Aspire keep Chronicle’s data in a Docker volume with a name that ends in <code>chronicle-data</code>. You can find it with <code>docker volume ls</code>. The two installs use separate volumes.</li>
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
