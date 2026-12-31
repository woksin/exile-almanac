import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { Page, Section } from '../Ui/Page';

const project = 'dotnet build ExileAlmanac.Mcp/ExileAlmanac.Mcp.csproj';
const examplePath = '/absolute/path/ExileAlmanac.Mcp/bin/Debug/net11.0/ExileAlmanac.Mcp.dll';

const Snippet = ({ label, text }: { label: string; text: string }) => {
    const [message, setMessage] = useState('');
    const copy = async () => {
        try {
            await navigator.clipboard.writeText(text);
            setMessage('Config copied.');
        } catch {
            setMessage('Could not copy. Select and copy the config below.');
        }
    };
    return (
        <>
            <div className='page-actions'><Button outlined label={label} onClick={() => void copy()} /></div>
            {message && <p className='quiet' role='status'>{message}</p>}
            <pre className='table-scroll'><code>{text}</code></pre>
        </>
    );
};

export const AskPage = () => {
    const [path, setPath] = useState('');
    const server = { command: 'dotnet', args: [path.trim() || examplePath] };
    const config = JSON.stringify({ mcpServers: { 'exile-almanac': server } }, null, 2);
    const vsCode = JSON.stringify({ servers: { 'exile-almanac': { type: 'stdio', ...server } } }, null, 2);
    return (
        <Page title='Ask your almanac' lead='Ask about your own play and check the answer against your records.'>
            <Section title='Get ready to connect'>
                <p>Leave the almanac running. In the project folder, build its local assistant bridge:</p>
                <pre className='table-scroll'><code>{project}</code></pre>
                <p>Your assistant starts the bridge on this machine. It reads the almanac at <code>http://localhost:5210</code>. There is no new network listener or token.</p>
                <label htmlFor='almanac-bridge-path'>Full path to the built ExileAlmanac.Mcp.dll</label>
                <input className='plain' id='almanac-bridge-path' value={path} placeholder={examplePath} onChange={event => setPath(event.currentTarget.value)} />
                <p>Set the path above before copying a config. If a config file already has servers, add just the <code>exile-almanac</code> entry.</p>
            </Section>
            <Section title='Claude Desktop, Claude Code and pi'>
                <ul className='facts'>
                    <li><strong>Claude Desktop:</strong> open Settings, Developer, Edit Config. Add the snippet to <code>claude_desktop_config.json</code>, then quit and reopen Claude.</li>
                    <li><strong>Claude Code:</strong> use <code>.mcp.json</code> in a trusted project, then restart Claude Code and approve the server when asked.</li>
                    <li><strong>pi:</strong> with the <code>pi-mcp-adapter</code> extension, add the snippet to an approved project <code>.mcp.json</code> and reload pi.</li>
                </ul>
                <Snippet label='Copy Claude and pi config' text={config} />
            </Section>
            <Section title='VS Code'>
                <p>Run <strong>MCP: Open User Configuration</strong> from the Command Palette and add the snippet. Start the server when VS Code asks.</p>
                <Snippet label='Copy VS Code config' text={vsCode} />
            </Section>
            <Section title='What your assistant can read'>
                <p>It can read session and week debriefs, claimed characters, deaths, maps, item prices, counted vault worth and recorded sales. It cannot edit the almanac, control the game, or read arbitrary files through this bridge.</p>
                <p>Your assistant provider receives the tool results it uses and may keep them. Only configure a client you trust. ChatGPT’s hosted connector cannot reach this local bridge.</p>
            </Section>
            <Section title='Questions to try'>
                <ul className='facts'>
                    <li>What stood out last week compared with my earlier weeks? Cite the debrief.</li>
                    <li>Where did my character die most recently, and what does the log actually say?</li>
                    <li>What moved in price while I played, and which records support that?</li>
                </ul>
            </Section>
            <Section title='Share a debrief instead'>
                <p>Open a recorded session or week, copy or download its Markdown, and review it before sharing. Ask your assistant to cite the links in the note.</p>
                <div className='page-actions'><Link to='/sessions'>Open Sessions</Link><Link to='/weeks'>Open Weeks</Link></div>
            </Section>
        </Page>
    );
};
